"""Build-time only: pyshp + shapely; pass the official dataset 7441 ZIP."""
import hashlib,io,json,sys,zipfile
from pathlib import Path
import shapefile
from shapely.geometry import shape
from shapely.ops import unary_union
from collections import defaultdict
archive=Path(sys.argv[1]);root=Path(__file__).resolve().parents[1]
with zipfile.ZipFile(archive) as z:
 stem='TOWN_MOI_1140318';encoding=z.read(stem+'.CPG').decode().strip()
 reader=shapefile.Reader(shp=io.BytesIO(z.read(stem+'.shp')),shx=io.BytesIO(z.read(stem+'.shx')),dbf=io.BytesIO(z.read(stem+'.dbf')),encoding=encoding)
 points=[]
 counties=defaultdict(list)
 for item in reader.iterShapeRecords():
  data=item.record.as_dict();polygon=shape(item.shape.__geo_interface__);point=polygon.representative_point();assert polygon.covers(point)
  counties[data['COUNTYNAME']].append(polygon)
  points.append(dict(County=data['COUNTYNAME'],District=data['TOWNNAME'],Code=data['TOWNCODE'],Longitude=point.x,Latitude=point.y))
assert len({(p['County'],p['District']) for p in points})==len(points)==368
result=dict(Source='https://data.gov.tw/dataset/7441',Edition=stem,License='政府資料開放授權條款第1版',ArchiveSha256=hashlib.sha256(archive.read_bytes()).hexdigest(),Method='Representative points inside official town polygons; not incident locations.',Points=points)
(root/'Assets/taiwan-district-points.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
print('Verified',len(points),'districts across',len({p['County'] for p in points}),'counties')

# Simplify the published boundaries for approximate point-in-county lookup.
rings=[]
for name, districts in counties.items():
 geometry=unary_union(districts).simplify(0.0007, preserve_topology=True)
 polygons=list(geometry.geoms) if geometry.geom_type=='MultiPolygon' else [geometry]
 for polygon in polygons:
  if polygon.area<0.0000001: continue
  rings.append({'County':name,'Rings':[[[round(x,5),round(y,5)] for x,y in ring.coords] for ring in [polygon.exterior,*polygon.interiors]]})
(root/'Assets/taiwan-county-areas.json').write_text(json.dumps(rings,ensure_ascii=False,separators=(',',':')),encoding='utf-8')
