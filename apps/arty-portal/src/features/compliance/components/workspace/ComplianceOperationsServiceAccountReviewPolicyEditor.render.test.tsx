import { renderToStaticMarkup } from 'react-dom/server'
import { describe, expect, it, vi } from 'vitest'
import ComplianceOperationsServiceAccountReviewPolicyEditor
  from './ComplianceOperationsServiceAccountReviewPolicyEditor'
import structuredSource from './ComplianceOperationsSettingsStructuredEditor.tsx?raw'

const configured = {
  allowedReviewCadenceKeys: ['Monthly', 'Quarterly'],
  defaultReviewCadenceKey: 'Monthly',
}

describe('Service Account review policy Settings editor', () => {
  it('renders a configured policy without creating changes during render', () => {
    const onChange = vi.fn()
    const markup = renderToStaticMarkup(
      <ComplianceOperationsServiceAccountReviewPolicyEditor
        configuration={configured} disabled={false} onChange={onChange}
      />,
    )
    expect(markup).toContain('Service Account review cadence policy')
    expect(markup).toContain('Default review cadence')
    expect(markup).toContain('Monthly')
    expect(onChange).not.toHaveBeenCalled()
  })

  it('renders all six switches disabled for a read-only user', () => {
    const markup = renderToStaticMarkup(
      <ComplianceOperationsServiceAccountReviewPolicyEditor
        configuration={configured} disabled onChange={vi.fn()}
      />,
    )
    const inputs = markup.match(/<input\b[^>]*type="checkbox"[^>]*>/g) ?? []
    expect(inputs).toHaveLength(6)
    expect(inputs.every(input => /\bdisabled(?:=""|(?=\s|>))/.test(input))).toBe(true)
  })

  it('shows unconfigured legacy policy without silently selecting a default', () => {
    const onChange = vi.fn()
    const markup = renderToStaticMarkup(
      <ComplianceOperationsServiceAccountReviewPolicyEditor
        configuration={{}} disabled={false} onChange={onChange}
      />,
    )
    expect(markup).toContain('No review cadence policy has been configured')
    expect(onChange).not.toHaveBeenCalled()
  })

  it('preserves malformed policy until an explicit authorized reset', () => {
    const onChange = vi.fn()
    const markup = renderToStaticMarkup(
      <ComplianceOperationsServiceAccountReviewPolicyEditor
        configuration={{ allowedReviewCadenceKeys: ['Unknown'] }}
        disabled onChange={onChange}
      />,
    )
    expect(markup).toContain('Reset review cadence policy')
    expect(markup).toContain('invalid values are preserved')
    expect(markup).toMatch(/<button\b[^>]*disabled=""/)
    expect(onChange).not.toHaveBeenCalled()
  })

  it('integrates into the existing Service Account Rules section with edit authority', () => {
    const source = structuredSource.replace(/\s+/g, ' ')
    expect(source).toContain('ComplianceOperationsServiceAccountReviewPolicyEditor')
    expect(source).toContain('disabled={saving || !current.canManage}')
    expect(source).toContain('disabled={props.disabled ?? true}')
    expect(source).toContain("case 'service-account-rules':")
  })

  it('blocks both the save handler and button when the policy is incomplete', () => {
    const source = structuredSource.replace(/\s+/g, ' ')
    expect(source).toContain('serviceAccountReviewPolicySaveError(configuration)')
    expect(source.match(/reviewPolicySaveBlocked/g)?.length).toBeGreaterThanOrEqual(3)
    expect(source).toContain('saveComplianceSettingsEditorSection(')
    expect(source).toContain('current.concurrencyToken')
  })
})
