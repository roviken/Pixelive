import assert from "node:assert/strict";
import { OBSTACLES, PLAYER_RADIUS, stepPlayerPosition, projectIso } from "../../server/dist/plaza.js";

for (const building of OBSTACLES.filter(o => o.kind === "aabb" && o.id !== "gift_stall")) {
  const {id, minX, maxX, minY, maxY} = building;
  const corner = stepPlayerPosition(minX - 0.46, minY - 0.26, 1, 0, 50);
  assert.ok(Math.abs(corner.x - (minX - 0.26)) < 0.001, id);
  const west = projectIso(minX, maxY), east = projectIso(maxX, minY);
  for (const [axis, edge, sign] of [["x",minX,1], ["x",maxX,-1], ["y",minY,1], ["y",maxY,-1]]) {
    const cross = axis === "x" ? "y" : "x";
    const middle = axis === "x" ? (minY+maxY)/2 : (minX+maxX)/2;
    let pos = {[axis]: edge - sign * 1.1, [cross]: middle};
    for (let i = 0; i < 20; i++) {
      pos = stepPlayerPosition(pos.x, pos.y, axis === "x" ? sign : 0, axis === "y" ? sign : 0, 50);
      assert.ok((edge - pos[axis]) * sign >= PLAYER_RADIUS - 0.0001, id);
    }
    assert.ok(Math.abs(Math.abs(pos[axis]-edge)-PLAYER_RADIUS)<0.001, id);
    for (let i = 0; i < 6; i++) {
      pos = stepPlayerPosition(pos.x, pos.y, axis === "x" ? sign : 1, axis === "y" ? sign : 1, 50);
      assert.ok((edge - pos[axis]) * sign >= PLAYER_RADIUS - 0.0001, id);
    }
    assert.ok(pos[cross] - middle > 0.8, id);
  }
  console.log(id, "4 sides blocked, diagonal slide passed, projected width", east.u-west.u);
}
