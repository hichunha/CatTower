const sharp = require("./node_modules/sharp");
require("sharp")("Tools/rat_demon_head.svg", {
  density: 300,
})
  .resize(512)
  .png()
  .toFile("Assets/Resources/WorldMap/RatDemonHead.png")
  .then(() => console.log("rendered"))
  .catch((e) => {
    console.error("FAIL", e.message);
    process.exit(1);
  });