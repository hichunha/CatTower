const sharp = require("./node_modules/sharp");
const [, , left, top, width, height, out] = process.argv;
require("sharp")("Assets/Resources/WorldMap/CampaignWorldMap.png")
  .extract({ left: +left, top: +top, width: +width, height: +height })
  .toFile(out)
  .then(() => console.log("ok"))
  .catch((e) => {
    console.error("FAIL", e.message);
    process.exit(1);
  });
