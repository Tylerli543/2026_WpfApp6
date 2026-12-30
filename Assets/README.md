# Map asset attribution

Source: https://github.com/nvkelso/natural-earth-vector/blob/master/geojson/ne_10m_admin_0_countries.geojson
Selected feature: ADM0_A3 = TWN. Retrieved 2026-12-28.
License: public domain. https://www.naturalearthdata.com/about/terms-of-use/

This coastline is a small-scale geographic overview, not an administrative boundary or navigation map. Offshore station points are plotted using the air-quality provider coordinates even when their islands are too small or absent in the source coastline.

## Tainan district representative points (ver10)

`tainan-district-points.json` contains 37 points derived from Ministry of the Interior / National Land Surveying and Mapping Center district polygons.

- Dataset: https://data.gov.tw/dataset/7441
- Edition: TOWN_MOI_1140318, TWD97 geographic coordinates (degrees), retrieved 2026-12-29.
- Official archive: https://www.tgos.tw/tgos/VirtualDir/Product/3fe61d4a-ca23-4f45-8aca-4a536f40f290/%E9%84%89%28%E9%8E%AE%E3%80%81%E5%B8%82%E3%80%81%E5%8D%80%29%E7%95%8C%E7%B7%9A1140318.zip
- License: Open Government Data License, version 1.0 (政府資料開放授權條款第1版).
- Method: Shapely `representative_point()` on each Tainan polygon, checked with `polygon.covers(point)`. These are points inside districts, not geometric centroids, district offices, fire stations, or incident locations. Used only for approximate map display, never navigation.
- Rebuild (optional): install Python `pyshp` and `shapely`, then run `python tools/build_district_points.py path/to/official.zip`. Python packages and the source ZIP are not app runtime dependencies. The JSON retains the archive SHA-256 for reproducibility.

The inspected district-office directory was not used: the final coordinates come solely from the district boundary dataset above. No personal names or incident addresses are bundled.

## Nationwide district points and county areas (ver13)

The same TOWN_MOI_1140318 archive provides 368 district representative points in 22 jurisdictions. The county area file dissolves the district polygons and simplifies the result with a 0.0007-degree tolerance. The parking navigator uses parking coordinates; district representative points are used for approximate fire map symbols only. The construction layer uses county areas for an explicitly labelled spatial estimate when the source omits the county. To reproduce both national assets run `python tools/build_national_points.py path/to/official.zip` with pyshp and Shapely installed.
