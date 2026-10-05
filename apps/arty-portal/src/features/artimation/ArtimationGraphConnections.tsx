import { useEffect, useId, useRef, useState } from 'react'
import { Box } from '@mui/material'
import { parseWorkflowGraph, type AuthoringCapabilities } from './artimationGraphModel'
type GraphEdge = { key: string; from: string; to: string; path: string }
export default function ArtimationGraphConnections({ text, nodes }: { text: string; nodes: AuthoringCapabilities['nodes'] }) {
  const svg = useRef<SVGSVGElement | null>(null); const marker = useId()
  const [layout, setLayout] = useState<{ width: number; height: number; edges: GraphEdge[] }>({ width: 1, height: 1, edges: [] })
  useEffect(() => {
    const parent = svg.current?.parentElement
    if (!parent) return
    let frame = 0
    const measure = () => {
      cancelAnimationFrame(frame)
      frame = requestAnimationFrame(() => {
        const base = parent.getBoundingClientRect()
        const boxes = new Map([...parent.querySelectorAll<HTMLElement>('[data-arty-node]')].map(element => [element.dataset.artyNode!, element.getBoundingClientRect()]))
        const graph = parseWorkflowGraph(text); const edges: GraphEdge[] = []; const seen = new Set<string>()
        for (const node of graph.nodes) {
          const source = boxes.get(node.id); if (!source) continue
          for (const port of nodes.find(type => type.type === node.type)?.ports ?? []) {
            const value = node[port.name]
            const targets = port.kind === 'single' ? [value] : port.kind === 'list' && Array.isArray(value) ? value : port.kind === 'map' && value && typeof value === 'object' ? Object.values(value) : []
            for (const target of targets.slice(0, 100)) {
              if (typeof target !== 'string') continue
              const destination = boxes.get(target); if (!destination || edges.length >= 1000) continue
              const identity = `${node.id}:${port.name}:${target}`
              if (seen.has(identity)) continue
              seen.add(identity)
              const x = source.right - base.left; const y = source.top - base.top + source.height / 2
              const toX = destination.right - base.left; const toY = destination.top - base.top + destination.height / 2
              const channel = Math.min(base.width - 5, Math.max(x, toX) + 10 + edges.length % 4 * 5)
              edges.push({ key: `${node.id}:${port.name}:${target}`, from: node.id, to: target,
                path: `M ${x} ${y} C ${channel} ${y}, ${channel} ${toY}, ${toX} ${toY}` })
            }
          }
        }
        setLayout({ width: Math.max(1, base.width), height: Math.max(1, base.height), edges })
      })
    }
    const observer = new ResizeObserver(measure); observer.observe(parent); measure()
    return () => { observer.disconnect(); cancelAnimationFrame(frame) }
  }, [text, nodes])
  return <Box component="svg" ref={svg} role="img" aria-label="Workflow connections" viewBox={`0 0 ${layout.width} ${layout.height}`}
    sx={{ position: 'absolute', inset: 0, width: '100%', height: '100%', pointerEvents: 'none', color: 'primary.main', overflow: 'hidden' }}>
    <defs><marker id={marker} viewBox="0 0 10 10" refX="9" refY="5" markerWidth="5" markerHeight="5" orient="auto-start-reverse"><path d="M 0 0 L 10 5 L 0 10 z" fill="currentColor" /></marker></defs>
    {layout.edges.map(edge => <path key={edge.key} d={edge.path} stroke="currentColor" strokeWidth="1.5" fill="none" markerEnd={`url(#${marker})`}><title>{edge.from} to {edge.to}</title></path>)}
  </Box>
}
