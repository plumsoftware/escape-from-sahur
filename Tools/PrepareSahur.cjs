// Offline conversion of source/Tung Tung Tung Sahur.glb from the original archive.
// node Tools/PrepareSahur.cjs <glb> <meshoptimizer-0.24.0/meshopt_simplifier.js>
const fs = require('node:fs');
const path = require('node:path');
const simplifier = require(path.resolve(process.argv[3]));
const data = fs.readFileSync(process.argv[2]);
const length = data.readUInt32LE(12);
const gltf = JSON.parse(data.toString('utf8', 20, 20 + length));
const target = path.join(__dirname, '../Assets/EscapeFromSahur/Resources');

function bytes(index) {
    const view = gltf.bufferViews[index];
    const start = 28 + length + (view.byteOffset || 0);
    return data.subarray(start, start + view.byteLength);
}

function read(index, type, components) {
    const accessor = gltf.accessors[index];
    const view = bytes(accessor.bufferView);
    if (accessor.componentType !== type || gltf.bufferViews[accessor.bufferView].byteStride)
        throw Error('Expected the original non-interleaved Sahur GLB');
    const ArrayType = type === 5125 ? Uint32Array : Float32Array;
    return new ArrayType(view.buffer, view.byteOffset + (accessor.byteOffset || 0), accessor.count * components);
}

async function prepare() {
    await simplifier.ready;
    if (gltf.meshes.length !== 1 || gltf.meshes[0].primitives.length !== 1)
        throw Error('Use the original single-mesh GLB');
    const part = gltf.meshes[0].primitives[0];
    const p = read(part.attributes.POSITION, 5126, 3);
    const normals = read(part.attributes.NORMAL, 5126, 3);
    const uv = read(part.attributes.TEXCOORD_0, 5126, 2);
    const source = read(part.indices, 5125, 1);
    const attrs = new Float32Array(p.length / 3 * 5);
    for (let i = 0; i < p.length / 3; i++) {
        for (let k = 0; k < 3; k++) attrs[5*i+k] = normals[3*i+k];
        attrs[5*i+3] = uv[2*i];
        attrs[5*i+4] = uv[2*i+1];
    }
    const [indices] = simplifier.simplifyWithAttributes(source, p, 3, attrs, 5,
        [.012, .012, .012, .08, .08], null, 300000, .015);
    const [remap, count] = simplifier.compactMesh(indices);
    const output = Buffer.alloc(8 + count * 32 + indices.length * 4);
    output.writeUInt32LE(count);
    output.writeUInt32LE(indices.length, 4);
    for (let i = 0; i < remap.length; i++) {
        if (remap[i] >= count) continue;
        const v = i * 3;
        let offset = 8 + remap[i] * 32;
        // A rotation around X preserves winding. Flip only the texture's V coordinate.
        for (const value of [p[v], -p[v+2], p[v+1], normals[v], -normals[v+2], normals[v+1], uv[2*i], 1-uv[2*i+1]])
            offset = output.writeFloatLE(value, offset);
    }
    output.set(new Uint8Array(indices.buffer, indices.byteOffset, indices.byteLength), 8 + count * 32);
    const color = gltf.materials[part.material].pbrMetallicRoughness.baseColorTexture;
    const image = gltf.images[gltf.textures[color.index].source];
    if (image.mimeType !== 'image/png') throw Error('Expected an embedded PNG');
    fs.writeFileSync(path.join(target, 'Sahur.bytes'), output);
    fs.writeFileSync(path.join(target, 'SahurWood.png'), bytes(image.bufferView));
}

prepare().catch(error => { console.error(error); process.exitCode = 1; });
