import { describe, expect, it } from 'vitest'
import { renderToStaticMarkup } from 'react-dom/server'
import { ThemeProvider } from '@mui/material'
import { createArtyTheme } from '../../app/theme'
import { complianceSettingsHelp } from '../../features/compliance/models/complianceSettingsHelp'
import { complianceSettingsSectionKeys } from '../../features/compliance/models/complianceOperationsSettingsWorkspaceModel'
import SettingHelp from './SettingHelp'

describe('Reusable settings information', () => {
  it('covers all existing Compliance Operations sections without creating settings', () => {
    expect(Object.keys(complianceSettingsHelp).sort()).toEqual([...complianceSettingsSectionKeys].sort())
  })
  it('provides administrator-facing context and examples for every section', () => {
    for (const metadata of Object.values(complianceSettingsHelp)) {
      for (const value of [metadata.name, metadata.description, metadata.controls, metadata.scope,
        metadata.expectedBehavior, metadata.example, metadata.consequence])
        expect(value?.trim().length).toBeGreaterThan(0)
      expect(JSON.stringify(metadata)).not.toMatch(/ConfigurationJson|TenantDbContext|canonical|GUID|jsonb/)
    }
  })
  for (const mode of ['light', 'dark'] as const) {
    it(`renders a named keyboard-operable information control in ${mode} theme`, () => {
      const html = renderToStaticMarkup(<ThemeProvider theme={createArtyTheme(mode)}>
        <SettingHelp metadata={complianceSettingsHelp['data-sources']} />
      </ThemeProvider>)
      expect(html).toContain('aria-label="About Data Sources"')
      expect(html).toContain('aria-haspopup="dialog"')
      expect(html).toContain('aria-expanded="false"')
      expect(html).toContain('type="button"')
    })
  }
})
