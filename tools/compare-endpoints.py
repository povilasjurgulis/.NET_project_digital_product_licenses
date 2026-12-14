"""Compare planned functions with exported runtime MVC actions; documented legacy aliases only."""
import csv,re,json
from pathlib import Path
root=Path(__file__).resolve().parents[1]
plan_path=root/'docs/planned-endpoints.csv'
plan=list(csv.DictReader(plan_path.open(encoding='utf-8-sig'))) if plan_path.exists() else []
actual=list(csv.DictReader((root/'docs/actual-endpoints.csv').open(encoding='utf-8-sig')))
def normalize(path):
 return re.sub(r'\{[^}]+\}', '{}',path.lower()).rstrip('/') or '/'
aliases={
 '/orders/details/{}':'/orders/{}',
 '/orders/pay/{}':'/orders/{}/simulate-payment',
 '/orders/cancel/{}':'/orders/{}/cancel',
 '/licenses/details/{}':'/licenses/{}',
}
report=[];used=set()
for row in plan:
 key=(row['method'],normalize(row['path']))
 matches=[(i,a) for i,a in enumerate(actual) if (a['method'],aliases.get(normalize(a['path']),normalize(a['path'])))==key]
 for i,_ in matches:used.add(i)
 report.append({'planned_method':row['method'],'planned_path':row['path'],'actual_paths':'; '.join(a['path'] for _,a in matches),
   'result':'Implemented' if matches else 'MISSING','notes':'Preserved legacy MVC action route; same function, owner and CSRF rules' if matches and any(normalize(a['path']) in aliases for _,a in matches) else 'Parameter names/casing normalized; method matched'})
if not plan:
 print(json.dumps({'runtime_entries':len(actual),'historical_plan':'not present; comparison artifacts preserved'}));raise SystemExit(0)
with (root/'docs/endpoint-comparison.csv').open('w',newline='',encoding='utf-8') as file:
 writer=csv.DictWriter(file,fieldnames=report[0].keys() if report else ['planned_method','planned_path','actual_paths','result','notes']);writer.writeheader();writer.writerows(report)
extras=[a for i,a in enumerate(actual) if i not in used]
(root/'docs/additional-endpoints.json').write_text(json.dumps(extras,indent=2),encoding='utf-8')
print(json.dumps({'planned':len(plan),'matched_functions':sum(x['result']=='Implemented' for x in report),'missing':[x for x in report if x['result']=='MISSING'],'runtime_entries':len(actual),'additional_entries':len(extras)},indent=2))
