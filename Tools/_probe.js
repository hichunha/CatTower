const s = require("fs").readFileSync("Assets/Resources/WorldMap/campaign_world_map.svg", "utf8");
const i = s.indexOf("GOLDEN CITADEL v6");
const j = s.indexOf('<path d="M3700 880q120-60');
console.log("start", i, "end", j);
console.log(s.slice(i - 40, j + 80));
