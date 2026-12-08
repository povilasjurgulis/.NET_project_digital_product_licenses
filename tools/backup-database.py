"""Read-only SQLite online backup. No migrations or automatic restore. Run before EF update."""
import argparse,datetime,hashlib,json,sqlite3,tempfile
from pathlib import Path
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('database',type=Path)
parser.add_argument('--destination',type=Path,default=Path(tempfile.gettempdir())/'LicenseManager.Practice-backups')
args=parser.parse_args();source=args.database.resolve(strict=True)
if not source.is_file():raise SystemExit('Database must be an existing file.')
args.destination.mkdir(parents=True,exist_ok=True)
target=args.destination/('verified-'+datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%fZ')+'.db')
def signature(connection):
 result={}
 for (table,) in connection.execute("SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name"):
  quoted='"'+table.replace('"','""')+'"'
  columns=[r[1] for r in connection.execute('PRAGMA table_info('+quoted+')')]
  rows=sorted(json.dumps(r,ensure_ascii=True,default=str,separators=(',',':')) for r in connection.execute('SELECT * FROM '+quoted))
  result[table]={'columns':columns,'rows':len(rows),'sha256':hashlib.sha256('\n'.join(rows).encode()).hexdigest()}
 return result
with sqlite3.connect(source.as_uri()+'?mode=ro',uri=True) as original,sqlite3.connect(target) as copy:
 original.backup(copy)
 if copy.execute('PRAGMA integrity_check').fetchone()!=('ok',) or list(copy.execute('PRAGMA foreign_key_check')):raise SystemExit('Backup integrity validation failed; do not migrate.')
 if signature(original)!=signature(copy):raise SystemExit('Source changed or backup verification failed; stop the server and retry.')
 manifest=signature(copy)
target.with_suffix('.manifest.json').write_text(json.dumps({'source':str(source),'backup':str(target),'tables':manifest},indent=2),encoding='utf-8')
print('Verified SQLite backup:',target)
print('Integrity and foreign keys: OK; all table signatures match. No migration was run.')
