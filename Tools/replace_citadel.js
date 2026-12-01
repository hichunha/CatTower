const fs = require("fs");
const svgPath = "Assets/Resources/WorldMap/campaign_world_map.svg";
let svg = fs.readFileSync(svgPath, "utf8");
const block = fs.readFileSync("Tools/_citadel_block.txt", "utf8");
const start = svg.indexOf("  <!-- ===== RAT CITADEL");
const end = svg.indexOf('  <path d="M3700 880q120-60');
const endIdx = svg.indexOf("\n", end);
if (start < 0 || end < 0) {
  console.error("markers not found", start, end);
  process.exit(1);
}
svg = svg.slice(0, start) + block + svg.slice(endIdx + 1);
fs.writeFileSync(svgPath, svg);
console.log("replaced", start, endIdx);
