using Microsoft.Extensions.Options;
using SkiaSharp;
using System.Buffers.Binary;
namespace LicenseManager.Web.Services;

public class PublicMediaOptions
{
    public string RootPath {get;set;}=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CreatorVault","PublicMedia");
}
public record UploadedMedia(string Key,string Poster,string ContentType,long Length,int Width,int Height);
public class PublicMediaStorage
{
    private readonly string root;
    private static readonly SemaphoreSlim imageDecoders=new(2,2);
    public PublicMediaStorage(IOptions<PublicMediaOptions> options,IOptions<FileStorageOptions> privateOptions,IWebHostEnvironment env)
    {
        root=Path.GetFullPath(options.Value.RootPath);
        string app=Path.GetFullPath(env.ContentRootPath),secret=Path.GetFullPath(privateOptions.Value.RootPath);
        static bool Within(string a,string b)=>a.Equals(b,StringComparison.OrdinalIgnoreCase)||a.StartsWith(b.TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
        string? sourceRoot=Path.GetDirectoryName(app);
        if(Within(root,app)||sourceRoot is not null && Directory.Exists(Path.Combine(sourceRoot,"LicenseManager.Core")) && Within(root,sourceRoot)||Within(root,secret)||Within(secret,root))throw new InvalidOperationException("Public media storage must be outside the application and separate from private ZIP storage.");
    }
    private string PathFor(string key)
    {
        if(!System.Text.RegularExpressions.Regex.IsMatch(key,"^[a-f0-9]{32}\\.(webp|gif|mp4|webm|tmp)$"))throw new BusinessException("Invalid media reference.");
        return Path.Combine(root,key);
    }
    public Stream? Open(string key){string path=PathFor(key);return System.IO.File.Exists(path)?new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,65536,FileOptions.Asynchronous):null;}
    public void Delete(string key){if(!string.IsNullOrEmpty(key))System.IO.File.Delete(PathFor(key));}
    public async Task<UploadedMedia> StoreAsync(IFormFile upload,bool cover,CancellationToken ct=default)
    {
        const long mb=1024*1024;
        if(upload.Length==0 || upload.Length>(cover?10:100)*mb)throw new BusinessException(cover?"Cover images must be at most 10 MB.":"Media must be at most 100 MB.");
        Directory.CreateDirectory(root);string temporary=Guid.NewGuid().ToString("N")+".tmp",key="",poster="";
        try{
            await using(var source=upload.OpenReadStream())await using(var output=new FileStream(PathFor(temporary),FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true)){
                byte[] buffer=new byte[65536];long length=0;int read;
                while((read=await source.ReadAsync(buffer,ct))>0){length+=read;if(length>upload.Length || length>(cover?10:100)*mb)throw new BusinessException("Media exceeds its size limit.");await output.WriteAsync(buffer.AsMemory(0,read),ct);}
                if(length!=upload.Length)throw new BusinessException("The upload was incomplete.");
            }
            byte[] header=new byte[32];using(var input=System.IO.File.OpenRead(PathFor(temporary)))input.ReadExactly(header.AsSpan(0,(int)Math.Min(input.Length,32)));
            bool mp4=header.AsSpan(4,4).SequenceEqual("ftyp"u8),webm=header.AsSpan(0,4).SequenceEqual(new byte[]{0x1a,0x45,0xdf,0xa3});
            int width,height;string content;
            if(mp4||webm){
                if(cover)throw new BusinessException("Use a JPEG, PNG or WebP cover image.");
                string extension=mp4?"mp4":"webm";key=Guid.NewGuid().ToString("N")+"."+extension;
                System.IO.File.Move(PathFor(temporary),PathFor(key));temporary="";
                if(mp4)ValidateMp4(PathFor(key));else ValidateWebm(PathFor(key));
                using var media=TagLib.File.Create(PathFor(key),TagLib.ReadStyle.Average);
                width=media.Properties.VideoWidth;height=media.Properties.VideoHeight;
                if(!media.Properties.MediaTypes.HasFlag(TagLib.MediaTypes.Video)||media.Properties.Duration<TimeSpan.Zero||media.Properties.Duration>TimeSpan.FromHours(2))throw new BusinessException("The file must contain a supported video of up to two hours.");
                Dimensions(width,height);content=mp4?"video/mp4":"video/webm";
                using var placeholder=new SKBitmap(640,360);using(var canvas=new SKCanvas(placeholder)){canvas.Clear(new SKColor(20,27,36));using var paint=new SKPaint{Color=new SKColor(139,92,246),IsAntialias=true};canvas.DrawCircle(320,180,60,paint);}
                poster=SaveImage(placeholder);
            }else{
                await imageDecoders.WaitAsync(ct);try{
                using var codec=SKCodec.Create(PathFor(temporary));
                if(codec is null)throw new BusinessException("Upload a valid JPEG, PNG, WebP, GIF, MP4 or WebM file.");
                var format=codec.EncodedFormat;
                if(format is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp or SKEncodedImageFormat.Gif) || cover && format==SKEncodedImageFormat.Gif)throw new BusinessException("This image format is not supported.");
                bool gif=format==SKEncodedImageFormat.Gif;
                if(upload.Length>(gif?20:10)*mb)throw new BusinessException(gif?"GIFs must be at most 20 MB.":"Images must be at most 10 MB.");
                width=codec.Info.Width;height=codec.Info.Height;Dimensions(width,height);
                if(codec.FrameCount>300 || (long)width*height*Math.Max(1,codec.FrameCount)>300_000_000)throw new BusinessException("The animation exceeds the decoding limit.");
                using var bitmap=new SKBitmap(new SKImageInfo(width,height,SKColorType.Bgra8888,SKAlphaType.Premul));
                if(codec.GetPixels(bitmap.Info,bitmap.GetPixels())!=SKCodecResult.Success)throw new BusinessException("The image is incomplete or malformed.");
                poster=SaveThumbnail(bitmap);
                if(gif)for(int frame=1;frame<codec.FrameCount;frame++)if(codec.GetPixels(bitmap.Info,bitmap.GetPixels(),new SKCodecOptions(frame))!=SKCodecResult.Success)throw new BusinessException("The GIF contains an incomplete frame.");
                if(gif){key=Guid.NewGuid().ToString("N")+".gif";System.IO.File.Copy(PathFor(temporary),PathFor(key));content="image/gif";}
                else{key=SaveImage(bitmap);content="image/webp";}
                }finally{imageDecoders.Release();}
            }
            return new(key,poster,content,new FileInfo(PathFor(key)).Length,width,height);
        }catch(Exception ex) when(ex is not OperationCanceledException && ex is not OutOfMemoryException){
            if(key!="")Delete(key);if(poster!="")Delete(poster);
            if(ex is BusinessException)throw;
            throw new BusinessException("The media could not be decoded. Use a valid supported file.");
        }finally{if(temporary!="")Delete(temporary);}
    }
    private static void Dimensions(int width,int height){if(width<=0 || height<=0 || width>8192 || height>8192 || (long)width*height>24_000_000)throw new BusinessException("Media dimensions must be at most 8192 pixels per side and 24 megapixels.");}
    private string SaveThumbnail(SKBitmap original)
    {
        float scale=Math.Min(1f,640f/Math.Max(original.Width,original.Height));
        using var bitmap=new SKBitmap(Math.Max(1,(int)(original.Width*scale)),Math.Max(1,(int)(original.Height*scale)));
        using(var canvas=new SKCanvas(bitmap)){canvas.DrawBitmap(original,new SKRect(0,0,bitmap.Width,bitmap.Height),SKSamplingOptions.Default);}
        return SaveImage(bitmap);
    }
    private string SaveImage(SKBitmap bitmap){string key=Guid.NewGuid().ToString("N")+".webp";try{using var image=SKImage.FromBitmap(bitmap);using var encoded=image.Encode(SKEncodedImageFormat.Webp,85);using var output=System.IO.File.Create(PathFor(key));encoded.SaveTo(output);return key;}catch{Delete(key);throw;}}
    private static void ValidateWebm(string path)
    {
        using var file=System.IO.File.OpenRead(path);
        static ulong Read(System.IO.Stream source,bool id){int first=source.ReadByte();if(first<=0)throw new BusinessException("Invalid WebM element.");int length=1,mask=128;while((first&mask)==0){length++;mask>>=1;}if(length>(id?4:8))throw new BusinessException("Invalid WebM element length.");ulong value=(ulong)(id?first:first&(mask-1));for(int i=1;i<length;i++){int next=source.ReadByte();if(next<0)throw new BusinessException("Truncated WebM element.");value=(value<<8)|(uint)next;}return value;}
        if(Read(file,true)!=0x1a45dfa3)throw new BusinessException("Invalid WebM header.");ulong header=Read(file,false);if(header>4096 || header>(ulong)(file.Length-file.Position))throw new BusinessException("Invalid WebM header size.");long end=file.Position+(long)header;bool webm=false;
        while(file.Position<end){ulong id=Read(file,true),size=Read(file,false);if(size>(ulong)(end-file.Position))throw new BusinessException("Truncated WebM header.");if(id==0x4282){if(size!=4)throw new BusinessException("Use a WebM container, rather than another Matroska format.");byte[] value=new byte[4];file.ReadExactly(value);webm=value.AsSpan().SequenceEqual("webm"u8);}else file.Position+=(long)size;}
        if(!webm || file.Position!=end || Read(file,true)!=0x18538067)throw new BusinessException("The WebM has no valid video segment.");
    }
    private static void ValidateMp4(string path)
    {
        using var file=System.IO.File.OpenRead(path);bool moov=false,mdat=false;byte[] header=new byte[16];int atoms=0;
        while(file.Position<file.Length){if(++atoms>10000 || file.Length-file.Position<8)throw new BusinessException("Malformed MP4 container.");long start=file.Position;file.ReadExactly(header.AsSpan(0,8));long size=BinaryPrimitives.ReadUInt32BigEndian(header);int minimum=8;
            if(size==1){file.ReadExactly(header.AsSpan(8,8));ulong large=BinaryPrimitives.ReadUInt64BigEndian(header.AsSpan(8));if(large>long.MaxValue)throw new BusinessException("Invalid MP4 size.");size=(long)large;minimum=16;}
            if(size==0)size=file.Length-start;
            if(size<minimum || size>file.Length-start)throw new BusinessException("Truncated MP4 container.");
            string type=System.Text.Encoding.ASCII.GetString(header,4,4);if(type=="moov"){moov=true;if(size>4*1024*1024)throw new BusinessException("MP4 metadata exceeds the supported limit.");}if(type=="mdat")mdat=true;file.Position=start+size;
        }
        if(!moov||!mdat)throw new BusinessException("The MP4 has no playable video container.");
    }
}
