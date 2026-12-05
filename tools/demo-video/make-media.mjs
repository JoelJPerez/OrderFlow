// Convierte output/demo.webm en docs/media/demo.mp4 (H.264) y docs/media/demo.gif (momentos
// destacados), usando las marcas de output/markers.json. Usa el ffmpeg del PATH y, si no hay,
// la imagen de Docker linuxserver/ffmpeg (así no hace falta instalarlo).

import { execFileSync, spawnSync } from 'node:child_process'
import { mkdir, readFile, stat } from 'node:fs/promises'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

const MAX_MP4_MB = 15
const MAX_GIF_MB = 8
const FFMPEG_IMAGE = 'linuxserver/ffmpeg:8.0.1'

const here = path.dirname(fileURLToPath(import.meta.url))
const repoRoot = path.resolve(here, '../..')
const rel = (file) => path.relative(repoRoot, file).split(path.sep).join('/')

const input = path.join(here, 'output', 'demo.webm')
const mediaDir = path.join(repoRoot, 'docs', 'media')
const mp4 = path.join(mediaDir, 'demo.mp4')
const gif = path.join(mediaDir, 'demo.gif')

const markers = JSON.parse(await readFile(path.join(here, 'output', 'markers.json'), 'utf8'))
const at = (name) => {
  const marker = markers.find((m) => m.name === name)
  if (!marker) throw new Error(`Falta la marca "${name}" en markers.json`)
  return marker.at
}

// [marca, desde (s después de la marca), duración (s)]: 15 a 20 s en total
const highlights = [
  ['dashboard', 0.4, 3.4],
  ['order-new', 12.5, 3.2],
  ['order-confirmed', 1.0, 4.4],
  ['stock-after', 0.3, 2.8],
  ['analytics', 0.6, 3.6],
  ['globex-products', 0.2, 2.4],
]

const hasLocalFfmpeg = spawnSync('ffmpeg', ['-version'], { stdio: 'ignore' }).status === 0

function ffmpeg(args) {
  const common = ['-hide_banner', '-loglevel', 'error', '-y']
  if (hasLocalFfmpeg) {
    execFileSync('ffmpeg', [...common, ...args], { cwd: repoRoot, stdio: 'inherit' })
  } else {
    execFileSync('docker', ['run', '--rm', '-v', `${repoRoot}:/work`, '-w', '/work', FFMPEG_IMAGE, ...common, ...args], {
      stdio: 'inherit',
      env: { ...process.env, MSYS_NO_PATHCONV: '1' },
    })
  }
}

const sizeMb = async (file) => (await stat(file)).size / 1024 / 1024

await mkdir(mediaDir, { recursive: true })

// MP4: H.264 + yuv420p (se reproduce en cualquier navegador) y faststart (empieza antes de bajar todo)
for (const crf of [20, 23, 26, 29]) {
  ffmpeg([
    '-i', rel(input),
    '-c:v', 'libx264', '-preset', 'slow', '-crf', String(crf), '-tune', 'stillimage',
    '-pix_fmt', 'yuv420p', '-movflags', '+faststart', '-an',
    rel(mp4),
  ])
  const size = await sizeMb(mp4)
  console.log(`demo.mp4: CRF ${crf}, ${size.toFixed(1)} MB`)
  if (size < MAX_MP4_MB) break
}

// GIF: cortes de los momentos destacados, una paleta propia por cuadro (stats_mode=diff da más
// peso a lo que cambia) y dithering ordenado, que comprime mejor que el de difusión
const total = highlights.reduce((sum, [, , duration]) => sum + duration, 0)
console.log(`GIF: ${highlights.length} cortes, ${total.toFixed(1)} s`)

for (const [width, fps] of [[1000, 12], [920, 12], [860, 10], [760, 10]]) {
  const cuts = highlights.map(([name, offset, duration], i) =>
    `[0:v]trim=start=${(at(name) + offset).toFixed(2)}:duration=${duration},setpts=PTS-STARTPTS[c${i}]`)
  const concat = `${highlights.map((_, i) => `[c${i}]`).join('')}concat=n=${highlights.length}:v=1:a=0[cut]`
  const filter = [
    ...cuts,
    concat,
    `[cut]fps=${fps},scale=${width}:-1:flags=lanczos,split[a][b]`,
    '[a]palettegen=max_colors=256:stats_mode=diff[palette]',
    '[b][palette]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle',
  ].join(';')

  ffmpeg(['-i', rel(input), '-filter_complex', filter, '-loop', '0', rel(gif)])
  const size = await sizeMb(gif)
  console.log(`demo.gif: ${width}px, ${fps} fps, ${size.toFixed(1)} MB`)
  if (size < MAX_GIF_MB) break
}

const [mp4Size, gifSize] = [await sizeMb(mp4), await sizeMb(gif)]
if (mp4Size >= MAX_MP4_MB || gifSize >= MAX_GIF_MB) {
  throw new Error(`Tamaños fuera de límite: mp4 ${mp4Size.toFixed(1)} MB, gif ${gifSize.toFixed(1)} MB`)
}
console.log(`Listo: ${rel(mp4)} (${mp4Size.toFixed(1)} MB) y ${rel(gif)} (${gifSize.toFixed(1)} MB)`)
