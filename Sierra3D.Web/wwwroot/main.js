// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

import { dotnet } from './_framework/dotnet.js'

const { setModuleImports, getAssemblyExports, getConfig } = await dotnet
    .withDiagnosticTracing(false)
    .withApplicationArgumentsFromQuery()
    .create();

setModuleImports('main.js', {
    window: {
        location: {
            href: () => globalThis.window.location.href
        }
    }
});

const config = getConfig();
const exports = await getAssemblyExports(config.mainAssemblyName);


const game = exports.GameBridge;
const canvas = document.getElementById('screen');
const ctx = canvas.getContext('2d');

window.addEventListener("keydown", e => {game.SetKey(e.code, true); if (e.code === "Space") e.preventDefault(); });
window.addEventListener("keyup", e => game.SetKey(e.code, false));

let last = performance.now();
function frame(now) {
    const dt = Math.min(0.05, (now - last) / 1000);
    last = now;
    game.Tick(dt);
    const bytes = game.GetFrameByte();
    const img = new ImageData(new Uint8ClampedArray(bytes), 800, 600);
    ctx.putImageData(img, 0, 0);
    requestAnimationFrame(frame);
}
requestAnimationFrame(frame);
