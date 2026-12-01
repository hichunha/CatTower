const fs = require("fs");
const svgPath = "Assets/Resources/WorldMap/campaign_world_map.svg";
let svg = fs.readFileSync(svgPath, "utf8");
const block = fs.readFileSync("Tools/_left_citadel.txt", "utf8");
const start = svg.indexOf("  <!-- ===== GOLDEN CITADEL");
const endMarker = "  <!-- Swamp pools and dead trees. -->";
const end = svg.indexOf(endMarker);
if (start < 0 || end < 0) {
  console.error("markers not found", start, end);
  process.exit(1);
}
svg = svg.slice(0, start) + block + svg.slice(end);
fs.writeFileSync(svgPath, svg);
console.log("replaced", start, end);
