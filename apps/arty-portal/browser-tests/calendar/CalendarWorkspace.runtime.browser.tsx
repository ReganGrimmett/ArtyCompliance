import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { page } from 'vitest/browser'
import { flushSync } from 'react-dom'
import { createRoot, type Root } from 'react-dom/client'
import CalendarWorkspacePage from '../../src/features/calendar/CalendarWorkspacePage'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { getOperatingCalendarPage, getArtimationCalendarPage, type OperatingCalendarPage } from '../../src/services/api/calendar'

vi.mock('../../src/services/api/calendar', () => ({ getOperatingCalendarPage: vi.fn(), getArtimationCalendarPage: vi.fn() }))
let root: Root
let host: HTMLDivElement
const context = (target = 'organization-a', permissions = ['calendar.view', 'artimation.automation.view']): ArtySessionValue => ({
  account: null, context: {
    organizationId: target, organizationName: target, targetOrganizationId: target, targetOrganizationName: target,
    actorOrganizationId: target, actorOrganizationName: target, role: 'Reader', accessPath: 'DirectMember',
    designation: null, accessGrantId: null, token: 'synthetic-test-only', permissions,
  }, workspaces: [], workspaceSessionKey: target, preferredWorkspaceKey: null, initializing: false, busy: false,
  error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {},
})
const result = (title: string, total = 1, skip = 0): OperatingCalendarPage => ({ skip, take: 25, total,
  items: [{ id: title, title, assessmentId: null, kindKey: 'Custom', status: 'Scheduled', atUtc: '2026-10-05T12:00:00Z', timeZoneId: 'UTC' }] })
function render(value = context()) {
  flushSync(() => root.render(<ArtySessionContext.Provider value={value}><CalendarWorkspacePage /></ArtySessionContext.Provider>))
}
beforeEach(() => {
  vi.resetAllMocks(); host = document.createElement('div'); host.style.width = '900px'; document.body.append(host); root = createRoot(host)
  vi.mocked(getOperatingCalendarPage).mockResolvedValue(result('Visible operating activity'))
  vi.mocked(getArtimationCalendarPage).mockResolvedValue({ kind: 'Planned', fromUtc: '', toUtc: '', hasMore: false, continuation: null,
    items: [{ key: 'planned-one', kind: 'Planned', scheduleId: 'schedule', scheduleVersionId: 'version', name: 'Governed planned collection', assessmentId: null,
      atUtc: '2026-10-05T12:00:00Z', status: 'Planned', configurationStatus: 'Active', throughUtc: null, rangeDisposition: null, jobId: null,
      runState: null, diagnosticCode: null, nextAttemptAtUtc: null }] })
})
afterEach(() => { flushSync(() => root.unmount()); host.remove() })

describe('Persisted Calendar workspace', () => {
  it('hides the previous Target immediately and ignores its late response', async () => {
    let resolveOld!: (value: OperatingCalendarPage) => void
    vi.mocked(getOperatingCalendarPage).mockImplementationOnce(() => new Promise(resolve => { resolveOld = resolve }))
    render(); await expect.poll(() => vi.mocked(getOperatingCalendarPage).mock.calls.length).toBe(1)
    render(context('organization-b'))
    await expect.poll(() => host.textContent).toContain('Visible operating activity')
    resolveOld(result('Old Target private activity'))
    await new Promise(resolve => setTimeout(resolve, 30))
    expect(host.textContent).not.toContain('Old Target private activity')
    expect(vi.mocked(getOperatingCalendarPage).mock.calls[0][4]?.aborted).toBe(true)
    expect(vi.mocked(getOperatingCalendarPage).mock.calls[1][0]).toBe('organization-b')
  })
  it('does not request or reveal data without Calendar permission', async () => {
    render(context('organization-a', []))
    await expect.poll(() => host.textContent).toContain('Calendar access is not available')
    expect(getOperatingCalendarPage).not.toHaveBeenCalled(); expect(getArtimationCalendarPage).not.toHaveBeenCalled()
  })
  it('loads the real planned projection and labels it as a preview', async () => {
    render(); await expect.poll(() => host.textContent).toContain('Visible operating activity')
    await page.getByRole('combobox', { name: 'Calendar view' }).click()
    await page.getByRole('option', { name: 'Planned collections' }).click()
    await expect.poll(() => host.textContent).toContain('Governed planned collection')
    expect(host.textContent).toContain('recurrence previews')
    expect(host.textContent).not.toContain('Visible operating activity')
    expect(vi.mocked(getArtimationCalendarPage).mock.calls[0][3]).toBe('Planned')
  })
  it('advances using the server page and hides prior rows', async () => {
    vi.mocked(getOperatingCalendarPage).mockResolvedValueOnce(result('First page activity', 26))
    vi.mocked(getOperatingCalendarPage).mockResolvedValueOnce(result('Next page activity', 26, 1))
    render(); await expect.poll(() => host.textContent).toContain('First page activity')
    await page.getByRole('button', { name: 'Next page', exact: true }).click()
    await expect.poll(() => host.textContent).toContain('Next page activity')
    expect(host.textContent).not.toContain('First page activity')
    expect(vi.mocked(getOperatingCalendarPage).mock.calls[1][3]).toBe(1)
  })
  it('recovers a failed read through Retry without stale data', async () => {
    vi.mocked(getOperatingCalendarPage).mockRejectedValueOnce(new Error('Synthetic unavailable API'))
    render(); await expect.poll(() => host.textContent).toContain('Unable to load this calendar view')
    await page.getByRole('button', { name: 'Retry', exact: true }).click()
    await expect.poll(() => host.textContent).toContain('Visible operating activity')
    expect(host.textContent).not.toContain('Unable to load this calendar view')
  })
  it('hides data on permission loss within the same Target and keeps the table contained', async () => {
    render(); await expect.poll(() => host.textContent).toContain('Visible operating activity')
    expect(host.scrollWidth).toBeLessThanOrEqual(902)
    render(context('organization-a', []))
    expect(host.textContent).not.toContain('Visible operating activity')
    expect(host.textContent).toContain('Calendar access is not available')
  })
})
