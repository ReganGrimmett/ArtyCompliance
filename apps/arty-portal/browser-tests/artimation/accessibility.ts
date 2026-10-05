import { act } from 'react'
import axe from 'axe-core'
import { expect } from 'vitest'
export async function assertArtimationAccessibility(host: HTMLElement) {
  // Settle actual UI transitions; include owned MUI portals as well as the route root.
  await act(async () => new Promise(done => setTimeout(done, 400)))
  const roots = [host, ...Array.from(document.querySelectorAll('.MuiModal-root'))]
  const results = await axe.run({ include: roots }, { runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21aa'] } })
  expect(results.violations.map(item => ({ id: item.id, impact: item.impact, nodes: item.nodes.map(node => ({ target: node.target, html: node.html, summary: node.failureSummary })) }))).toEqual([])
}