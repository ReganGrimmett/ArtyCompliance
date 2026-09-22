import { describe, expect, it } from 'vitest'
import { getContrastRatio } from '@mui/material/styles'
import { createArtyTheme } from '../../app/theme'
import { artyActionDefinitions, artyActionIntents, artyActionSx, artyActionTokens } from './artyActionTokens'

describe('Arty semantic action tokens', () => {
  it('defines every required action intent exactly once', () => {
    expect(artyActionIntents).toHaveLength(20)
    expect(new Set(artyActionIntents).size).toBe(20)
    expect(Object.keys(artyActionDefinitions).sort()).toEqual([...artyActionIntents].sort())
  })
  it('keeps confirm in success and reject and delete in error', () => {
    for (const intent of ['approve', 'confirm'] as const)
      expect(artyActionDefinitions[intent].family).toBe('success')
    for (const intent of ['decline', 'reject', 'delete'] as const)
      expect(artyActionDefinitions[intent].family).toBe('error')
  })
  it('distinguishes persisted-data refresh from external synchronization', () => {
    expect(artyActionDefinitions.refresh.family).toBe('warning')
    expect(artyActionDefinitions.sync.family).toBe('info')
    expect(artyActionDefinitions.refresh.variant).not.toBe(artyActionDefinitions.sync.variant)
  })
  it('keeps primary creation and saving distinct from neutral cancellation', () => {
    expect(artyActionDefinitions.create.family).toBe('primary')
    expect(artyActionDefinitions.save.family).toBe('primary')
    expect(artyActionDefinitions.cancel.family).toBe('neutral')
    expect(artyActionDefinitions.back.family).toBe('secondary')
  })
  for (const mode of ['light', 'dark'] as const) {
    it(`meets text and focus contrast for all enabled ${mode} action states`, () => {
      const theme = createArtyTheme(mode)
      for (const intent of artyActionIntents) {
        for (const variant of ['contained', 'outlined', 'text'] as const) {
          const tokens = artyActionTokens(theme, intent, variant)
          for (const state of [tokens.default, tokens.hover, tokens.pressed])
            expect(getContrastRatio(state.foreground, state.background)).toBeGreaterThanOrEqual(4.5)
          expect(getContrastRatio(tokens.focus, theme.palette.background.paper)).toBeGreaterThanOrEqual(3)
        }
      }
    })
  }
  it('sets readable targets and explicit focus, pressed, and disabled states', () => {
    const sx = artyActionSx(createArtyTheme('light'), 'save', 'contained')
    expect(sx.minHeight).toBe(44)
    expect(sx['&:active']).toBeDefined()
    expect(sx['&.Mui-disabled']).toBeDefined()
    expect(sx['&.Mui-focusVisible, &:focus-visible'].outlineOffset).toBe(3)
  })
})
