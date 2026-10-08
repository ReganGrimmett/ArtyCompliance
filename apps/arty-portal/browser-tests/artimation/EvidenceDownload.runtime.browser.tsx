import { afterEach, expect, it, vi } from 'vitest'
import { executeAuthorizedDownload, fetchAuthorizedEvidenceBlob, type AuthorizedEvidenceFile } from '../../src/features/evidence/evidenceDownload'

async function authorization(bytes: Uint8Array, overrides: Partial<AuthorizedEvidenceFile> = {}): Promise<AuthorizedEvidenceFile> {
  const digest = await crypto.subtle.digest('SHA-256', bytes)
  const sha256Hash = Array.from(new Uint8Array(digest)).map(value => value.toString(16).padStart(2, '0')).join('')
  return {
    downloadUri: 'https://storage.example/evidence',
    expiresAtUtc: '2099-10-07T20:00:00Z',
    requiredHeaders: { 'x-evidence': 'authorized' },
    fileName: 'conditional-access.capture',
    contentType: 'image/png',
    fileSizeBytes: bytes.byteLength,
    sha256Hash,
    ...overrides,
  }
}

afterEach(() => {
  vi.restoreAllMocks()
  vi.unstubAllGlobals()
  document.body.replaceChildren()
})

it('downloads verified PNG evidence directly through the browser attachment flow', async () => {
  const bytes = new TextEncoder().encode('verified png evidence')
  const approved = await authorization(bytes)
  const request = vi.fn().mockResolvedValue(new Response(bytes, { status: 200 }))
  vi.stubGlobal('fetch', request)
  vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:verified-evidence')
  const revoke = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined)
  let clickedDownload = ''
  let clickedTarget = ''
  let clickedHref = ''
  vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (this: HTMLAnchorElement) {
    clickedDownload = this.download
    clickedTarget = this.target
    clickedHref = this.href
  })

  await executeAuthorizedDownload(approved)
  await new Promise(resolve => window.setTimeout(resolve, 0))

  expect(request).toHaveBeenCalledWith('https://storage.example/evidence', expect.objectContaining({ headers: { 'x-evidence': 'authorized' }, credentials: 'omit', cache: 'no-store' }))
  expect(clickedDownload).toBe('conditional-access.png')
  expect(clickedTarget).toBe('')
  expect(clickedHref).toBe('blob:verified-evidence')
  expect(revoke).toHaveBeenCalledWith('blob:verified-evidence')
})

it('refuses to preview evidence whose bytes do not match the immutable hash', async () => {
  const approved = await authorization(new TextEncoder().encode('expected'))
  const tampered = new TextEncoder().encode('tampered')
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(tampered, { status: 200 })))

  await expect(fetchAuthorizedEvidenceBlob({ ...approved, fileSizeBytes: tampered.byteLength })).rejects.toThrow('does not match its immutable record')
})
