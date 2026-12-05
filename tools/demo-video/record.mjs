// Graba el recorrido de demostración del README contra el stack de Docker Compose.
//
//   docker compose up -d --build --wait     (en la raíz del repo, con datos demo)
//   npm install && npm run setup             (una vez: Playwright y Chromium)
//   npm run record                           → output/demo.webm y output/markers.json
//   npm run media                            → docs/media/demo.mp4 y docs/media/demo.gif
//
// DEMO_URL cambia la URL base (por defecto http://localhost:8080).

import { chromium } from 'playwright'
import { mkdir, rm, rename, writeFile } from 'node:fs/promises'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

const BASE_URL = process.env.DEMO_URL ?? 'http://localhost:8080'
const SIZE = { width: 1440, height: 900 }
const PASSWORD = 'Password123!'

const here = path.dirname(fileURLToPath(import.meta.url))
const outputDir = path.join(here, 'output')
const rawDir = path.join(outputDir, 'raw')

// Playwright no graba el puntero: un cursor dibujado en la página sigue los eventos del mouse
// y hace un pulso en cada clic, para que se entienda qué se está tocando.
const cursorScript = () => {
  const install = () => {
    if (document.getElementById('demo-cursor')) return
    const style = document.createElement('style')
    style.textContent = `
      #demo-cursor { position: fixed; left: 0; top: 0; width: 26px; height: 26px; z-index: 2147483647;
        pointer-events: none; transition: transform 40ms linear; }
      #demo-cursor svg { filter: drop-shadow(0 1px 2px rgba(0,0,0,.45)); }
      #demo-cursor .pulse { position: absolute; left: -14px; top: -14px; width: 28px; height: 28px;
        border-radius: 50%; background: rgba(25,118,210,.35); transform: scale(0); opacity: 0; }
      #demo-cursor.down .pulse { animation: demo-pulse 450ms ease-out; }
      @keyframes demo-pulse { from { transform: scale(.4); opacity: 1 } to { transform: scale(1.6); opacity: 0 } }`
    document.head.appendChild(style)

    const cursor = document.createElement('div')
    cursor.id = 'demo-cursor'
    cursor.innerHTML = `<div class="pulse"></div>
      <svg width="26" height="26" viewBox="0 0 26 26"><path d="M3 2 L3 21 L8 16.5 L11.5 24 L14.5 22.6 L11 15.4 L18 15.4 Z"
        fill="#fff" stroke="#111" stroke-width="1.6" stroke-linejoin="round"/></svg>`
    const last = JSON.parse(sessionStorage.getItem('demo-cursor') ?? '[720,450]')
    cursor.style.transform = `translate(${last[0]}px, ${last[1]}px)`
    document.body.appendChild(cursor)

    document.addEventListener('mousemove', (event) => {
      cursor.style.transform = `translate(${event.clientX}px, ${event.clientY}px)`
      sessionStorage.setItem('demo-cursor', JSON.stringify([event.clientX, event.clientY]))
    }, true)
    document.addEventListener('mousedown', () => {
      cursor.classList.remove('down')
      void cursor.offsetWidth
      cursor.classList.add('down')
    }, true)
  }
  if (document.body) install()
  else document.addEventListener('DOMContentLoaded', install)
}

await rm(outputDir, { recursive: true, force: true })
await mkdir(rawDir, { recursive: true })

const browser = await chromium.launch()
const context = await browser.newContext({
  viewport: SIZE,
  deviceScaleFactor: 1,
  locale: 'es-CO',
  timezoneId: 'America/Bogota',
  recordVideo: { dir: rawDir, size: SIZE },
})
await context.addInitScript(cursorScript)

const page = await context.newPage()
page.setDefaultTimeout(15_000)
const startedAt = Date.now()

// Segundos de cada escena dentro del video: make-media.mjs arma el GIF con ellas
const markers = []
const mark = (name) => markers.push({ name, at: (Date.now() - startedAt) / 1000 })

const pause = (ms) => page.waitForTimeout(ms)

async function moveTo(locator, { left = false } = {}) {
  await locator.scrollIntoViewIfNeeded()
  const box = await locator.boundingBox()
  if (!box) throw new Error(`Elemento sin posición: ${locator}`)
  // left: junto al borde izquierdo de la celda, para no tapar el número (alineado a la derecha)
  const x = left ? box.x + 12 : box.x + box.width / 2
  await page.mouse.move(x, box.y + box.height / 2, { steps: 28 })
}

const hoverCell = (sku, field) =>
  moveTo(productRow(sku).locator(`[data-field="${field}"]`), { left: true })

async function click(locator, after = 500) {
  await moveTo(locator)
  await pause(220)
  await locator.click()
  await pause(after)
}

async function type(locator, text, after = 400) {
  await click(locator, 150)
  await locator.pressSequentially(text, { delay: 70 })
  await pause(after)
}

async function smoothScroll(deltaY, steps = 12) {
  for (let i = 0; i < steps; i++) {
    await page.mouse.wheel(0, deltaY / steps)
    await pause(35)
  }
}

async function login(email) {
  await page.getByRole('button', { name: 'Entrar' }).waitFor()
  await pause(900)
  await type(page.getByLabel('Email'), email, 250)
  await type(page.getByLabel('Contraseña'), PASSWORD, 300)
  await click(page.getByRole('button', { name: 'Entrar' }), 200)
  await page.getByRole('heading', { name: 'Dashboard' }).waitFor()
  await page.waitForLoadState('networkidle')
}

const nav = (name) => page.getByRole('navigation').getByRole('link', { name, exact: true })
const grid = () => page.getByRole('grid')
const productRow = (sku) => grid().getByRole('row').filter({ hasText: sku })

async function searchProducts(text) {
  await type(page.getByLabel('Buscar por nombre o SKU'), text, 200)
  await page.waitForLoadState('networkidle')
  await pause(700)
}

try {
  // 1. Login como Admin de Acme
  await page.goto(`${BASE_URL}/login`)
  mark('login')
  await login('admin@acme.com')

  // 2. Dashboard
  mark('dashboard')
  await pause(2200)
  await moveTo(page.getByText('Ventas de los últimos 30 días'))
  await page.mouse.move(820, 560, { steps: 40 })
  await pause(1600)
  await smoothScroll(420)
  await pause(2200)
  await smoothScroll(-420)
  await pause(600)

  // 3. Productos: búsqueda y ajuste de stock
  await click(nav('Productos'), 300)
  await grid().waitFor()
  mark('products')
  await pause(1500)
  await searchProducts('taladro')
  await hoverCell('ACME-DRILL-18V', 'quantityOnHand')
  await pause(1500)
  await click(productRow('ACME-DRILL-18V').getByRole('menuitem', { name: 'Ajustar stock' }).or(
    productRow('ACME-DRILL-18V').getByRole('button', { name: 'Ajustar stock' })), 600)
  mark('stock-adjust')
  const dialog = page.getByRole('dialog')
  await type(dialog.getByLabel('Cantidad'), '40', 1600)
  await click(dialog.getByRole('button', { name: 'Aplicar ajuste' }), 300)
  await dialog.waitFor({ state: 'hidden' })
  await page.waitForLoadState('networkidle')
  await hoverCell('ACME-DRILL-18V', 'quantityAvailable')
  await pause(2200)

  // 4. Pedido con dos líneas
  await click(nav('Pedidos'), 300)
  await grid().waitFor()
  await pause(1300)
  await click(page.getByRole('link', { name: 'Nuevo pedido' }), 300)
  mark('order-new')
  await type(page.getByLabel('Empresa cliente'), 'Constructora Andina S.A.S.', 500)

  const pickers = page.getByLabel('Producto', { exact: true })
  const quantities = page.getByLabel('Cantidad', { exact: true })

  await type(pickers.nth(0), 'taladro', 200)
  await page.waitForLoadState('networkidle')
  await click(page.getByRole('option', { name: /ACME-DRILL-18V/ }), 300)
  await quantities.nth(0).fill('')
  await type(quantities.nth(0), '6', 500)

  await click(page.getByRole('button', { name: 'Agregar línea' }), 400)
  await type(pickers.nth(1), 'casco', 200)
  await page.waitForLoadState('networkidle')
  await click(page.getByRole('option', { name: /ACME-HELMET/ }), 300)
  await quantities.nth(1).fill('')
  await type(quantities.nth(1), '12', 600)
  await moveTo(page.getByText('Total estimado'))
  await pause(1500)
  await click(page.getByRole('button', { name: 'Crear pedido' }), 300)

  // 5. Confirmar y despachar
  await page.getByRole('button', { name: 'Confirmar pedido' }).waitFor()
  mark('order-draft')
  await pause(2000)
  await click(page.getByRole('button', { name: 'Confirmar pedido' }), 300)
  await page.getByRole('button', { name: 'Despachar' }).waitFor()
  mark('order-confirmed')
  await pause(1800)
  await click(page.getByRole('button', { name: 'Despachar' }), 700)
  await click(page.getByRole('dialog').getByRole('button', { name: 'Despachar' }), 300)
  await page.getByRole('dialog').waitFor({ state: 'hidden' })
  await page.getByRole('button', { name: 'Marcar como entregado' }).waitFor()
  mark('order-shipped')
  await pause(2400)

  // 6. El stock después del despacho: salen 6 taladros de bodega y se libera la reserva
  await click(nav('Productos'), 300)
  await grid().waitFor()
  await searchProducts('taladro')
  mark('stock-after')
  await hoverCell('ACME-DRILL-18V', 'quantityOnHand')
  await pause(1200)
  await hoverCell('ACME-DRILL-18V', 'quantityAvailable')
  await pause(2000)

  // 7. Analítica
  await click(nav('Analítica'), 300)
  await page.getByRole('heading', { name: 'Analítica' }).waitFor()
  await page.waitForLoadState('networkidle')
  mark('analytics')
  await pause(2800)
  await smoothScroll(520, 16)
  await pause(2600)
  await smoothScroll(-520, 16)
  await pause(800)

  // 8. Otro tenant: Globex solo ve sus propios datos
  await click(page.getByRole('button', { name: 'Cerrar sesión' }), 300)
  mark('logout')
  await login('admin@globex.com')
  mark('globex-dashboard')
  await pause(2600)
  await click(nav('Productos'), 300)
  await grid().waitFor()
  await page.waitForLoadState('networkidle')
  mark('globex-products')
  await pause(2400)
  await searchProducts('ACME')
  await pause(1600)
  await click(nav('Pedidos'), 300)
  await grid().waitFor()
  await page.waitForLoadState('networkidle')
  mark('globex-orders')
  await pause(2600)
  mark('end')
} finally {
  const video = page.video()
  await context.close()
  await browser.close()
  if (video) await rename(await video.path(), path.join(outputDir, 'demo.webm'))
  await writeFile(path.join(outputDir, 'markers.json'), JSON.stringify(markers, null, 2))
  await rm(rawDir, { recursive: true, force: true })
}

console.log(`Video: ${path.join(outputDir, 'demo.webm')} (${markers.at(-1)?.at.toFixed(1)} s)`)
