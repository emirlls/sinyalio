#!/usr/bin/env bash
# Downloads the administrative boundaries (province, district, neighbourhood) of the pilot cities from the public
# Overpass API, one file per city, with exponential backoff (the public endpoint is often at capacity).
# Usage: tools/osm/fetch-boundaries.sh <output-dir> [iso-code...]   (e.g. TR-26 for Eskişehir)
# Provinces are looked up by their ISO 3166-2 code, which avoids depending on the shell's text encoding.
# The output is raw Overpass JSON (out geom); tools/Sinyalio.AreaImport turns it into the seed file.
set -euo pipefail

OUT="${1:?output directory}"; shift
CITIES=("$@")
if [ ${#CITIES[@]} -eq 0 ]; then
  # Eskişehir, İstanbul, Ankara, İzmir, Bursa, Kocaeli, Konya, Antalya
  CITIES=("TR-26" "TR-34" "TR-06" "TR-35" "TR-16" "TR-41" "TR-42" "TR-07")
fi
ENDPOINT="${OVERPASS_URL:-https://overpass-api.de/api/interpreter}"
mkdir -p "$OUT"

for city in "${CITIES[@]}"; do
  file="$OUT/osm-$city.json"
  if [ -s "$file" ] && head -c 1 "$file" | grep -q '{'; then echo "skip $city"; continue; fi
  query="[out:json][timeout:900];
rel[\"boundary\"=\"administrative\"][\"admin_level\"=\"4\"][\"ISO3166-2\"=\"$city\"]->.province;
.province map_to_area->.p;
(.province; rel(area.p)[\"boundary\"=\"administrative\"][\"admin_level\"~\"^(6|8)\$\"];);
out geom;"
  wait=30
  for attempt in 1 2 3 4 5 6 7 8; do
    if curl -sf --max-time 1200 -A "sinyalio-area-import" "$ENDPOINT" --data-urlencode "data=$query" -o "$file.part" \
       && head -c 1 "$file.part" | grep -q '{' \
       && grep -q "\"type\": \"relation\"" "$file.part" \
       && ! grep -q "\"remark\": *\"runtime error" "$file.part"; then
      mv "$file.part" "$file"; echo "ok $city $(wc -c < "$file") bytes"; break
    fi
    rm -f "$file.part"; echo "retry $city in ${wait}s (attempt $attempt)"; sleep "$wait"; wait=$((wait * 2))
  done
  [ -s "$file" ] || { echo "failed $city"; exit 1; }
  sleep 10
done
