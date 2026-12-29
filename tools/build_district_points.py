"""Optional build-time tool: pip install pyshp shapely, then pass the official ZIP path.
The WPF app uses the generated JSON; Python packages are not runtime dependencies.
"""
import hashlib
import io
import json
import sys
import zipfile
from pathlib import Path
import shapefile
from shapely.geometry import shape

root = Path(__file__).resolve().parents[1]
archive = Path(sys.argv[1])
with zipfile.ZipFile(archive) as z:
    stem = "TOWN_MOI_1140318"
    encoding = z.read(stem + ".CPG").decode().strip()
    reader = shapefile.Reader(shp=io.BytesIO(z.read(stem + ".shp")),
                             shx=io.BytesIO(z.read(stem + ".shx")),
                             dbf=io.BytesIO(z.read(stem + ".dbf")), encoding=encoding)
    points = []
    for item in reader.iterShapeRecords():
        data = item.record.as_dict()
        if data["COUNTYNAME"] != "臺南市":
            continue
        polygon = shape(item.shape.__geo_interface__)
        point = polygon.representative_point()
        assert polygon.covers(point)
        points.append({"District": data["TOWNNAME"], "Code": data["TOWNCODE"],
                       "Longitude": point.x, "Latitude": point.y})
assert len(points) == len({p["District"] for p in points}) == 37
result = {"Source": "https://data.gov.tw/dataset/7441", "Edition": "TOWN_MOI_1140318",
          "License": "政府資料開放授權條款第1版", "ArchiveSha256": hashlib.sha256(archive.read_bytes()).hexdigest(),
          "Method": "Shapely representative_point (point on surface), TWD97 geographic degrees, approximate display only; not incident coordinates or district centroids.",
          "Points": sorted(points, key=lambda p: p["Code"])}
(root/"Assets/tainan-district-points.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
print("Generated and verified 37 points inside official district polygons.")
