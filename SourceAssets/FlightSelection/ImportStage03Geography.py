import json,urllib.request,pathlib,hashlib,math,datetime
root=pathlib.Path(r'D:\AmenUnityProject\AirplanemodeStudy')
source=root/'SourceAssets'/'FlightSelection'; source.mkdir(parents=True,exist_ok=True)
url='https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson/ne_110m_admin_0_countries.geojson'
raw=urllib.request.urlopen(url,timeout=60).read();(source/'ne_110m_admin_0_countries.geojson').write_bytes(raw)
data=json.loads(raw);countries=[];boundaries=[]
for f in data['features']:
 p=f['properties']; key=p.get('ISO_A2_EH') or p['ADM0_A3']; continent=p.get('CONTINENT','')
 if continent in ['North America','South America']: continent='Americas'
 countries.append({'id':key,'name':p.get('NAME_EN') or p['NAME'],'continent':continent,'longitude':p['LABEL_X'],'latitude':p['LABEL_Y']})
 geom=f['geometry'];polys=geom['coordinates'] if geom['type']=='MultiPolygon' else [geom['coordinates']]
 for polygon in polys:
  ring=polygon[0];result=[]
  for lon,lat in ring:
   if not result or math.hypot((lon-result[-1]['x'])*math.cos(math.radians(lat)),lat-result[-1]['y'])>=.38: result.append({'x':lon,'y':lat})
  if len(result)>2:
   if result[0]!=result[-1]:result.append(result[0])
   boundaries.append({'countryId':key,'points':result})
out={'sourceName':'Natural Earth 1:110m admin-0 countries','sourceUrl':url,'retrievedAtUtc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'sourceSha256':hashlib.sha256(raw).hexdigest(),'countries':countries,'boundaries':boundaries}
target=root/'Assets'/'AirplaneMode'/'Data'/'FlightSelection'/'Geography';target.mkdir(parents=True,exist_ok=True)
(target/'natural-earth-110m.json').write_text(json.dumps(out,ensure_ascii=False,separators=(',',':')),encoding='utf-8')
(source/'SOURCE.md').write_text('Natural Earth public-domain geographic data.\nSource: '+url+'\nTerms: https://www.naturalearthdata.com/about/terms-of-use/\nSHA256: '+out['sourceSha256']+'\nOuter rings only; distance simplification 0.38 degrees; not a flight duration source.\n',encoding='utf-8')
print(json.dumps({'countries':len(countries),'rings':len(boundaries),'points':sum(len(b['points']) for b in boundaries),'bytes':(target/'natural-earth-110m.json').stat().st_size,'sha256':out['sourceSha256']}))
