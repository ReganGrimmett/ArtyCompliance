import { describe, expect, it } from 'vitest'
import { renderToStaticMarkup } from 'react-dom/server'
import { ThemeProvider } from '@mui/material'
import { createArtyTheme } from '../../app/theme'
import ArtyActionButton from './ArtyActionButton'

describe('Arty action button rendering', () => {
  it('retains a text label, semantic intent, and safe button type', () => {
    const html = renderToStaticMarkup(<ThemeProvider theme={createArtyTheme('light')}>
      <ArtyActionButton intent="approve">Approve change</ArtyActionButton>
    </ThemeProvider>)
    expect(html).toContain('type="button"')
    expect(html).toContain('data-action-intent="approve"')
    expect(html).toContain('Approve change')
  })
  it('keeps a disabled-state reason keyboard discoverable', () => {
    const html = renderToStaticMarkup(<ThemeProvider theme={createArtyTheme('dark')}>
      <ArtyActionButton intent="confirm" disabled disabledReason="Select an owner before confirming.">
        Confirm
      </ArtyActionButton>
    </ThemeProvider>)
    expect(html).toContain('tabindex="0"')
    expect(html).toContain('aria-describedby=')
    expect(html).toContain('Select an owner before confirming.')
    expect(html).toContain('disabled=""')
  })
  it('uses the native loading state and accessible progress indicator', () => {
    const html = renderToStaticMarkup(<ThemeProvider theme={createArtyTheme('light')}>
      <ArtyActionButton intent="save" loading>Save settings</ArtyActionButton>
    </ThemeProvider>)
    expect(html).toContain('aria-busy="true"')
    expect(html).toContain('role="progressbar"')
    expect(html).toContain('disabled=""')
  })
})
