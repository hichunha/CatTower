const sharp = require("./node_modules/sharp");
require("sharp")("Assets/Resources/WorldMap/campaign_world_map.svg", {
  density: 300,
})
  .resize(4800)
  .png()
  .toFile("Assets/Resources/WorldMap/CampaignWorldMap.png")
  .then(() => console.log("rendered"))
  .catch((e) => {
    console.error("FAIL", e.message);
    process.exit(1);
  });
