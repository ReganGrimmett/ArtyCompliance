export type AuthorizedEvidenceFile = {
  downloadUri: string
  expiresAtUtc: string
  requiredHeaders: Record<string, string>
  fileName: string
  contentType: string
  fileSizeBytes: number
  sha256Hash: string
}

type WritableDownload = {
  write: (data: Uint8Array) => Promise<void>
  close: () => Promise<void>
  abort: (reason?: unknown) => Promise<void>
}

type SaveFileHandle = {
  createWritable: () => Promise<WritableDownload>
}

type SaveFilePicker = (
  options: { suggestedName: string },
) => Promise<SaveFileHandle>

type WindowWithSavePicker = Window & {
  showSaveFilePicker?: SaveFilePicker
}

const maximumBufferedDownloadBytes =
  64 * 1024 * 1024

function validatedTransfer(
  authorization: AuthorizedEvidenceFile,
) {
  const url = new URL(
    authorization.downloadUri,
  )

  if (url.protocol !== 'https:') {
    throw new Error(
      'The storage provider returned an insecure download URL.',
    )
  }

  const expiresAt = new Date(
    authorization.expiresAtUtc,
  )

  if (
    Number.isNaN(expiresAt.getTime()) ||
    expiresAt.getTime() <= Date.now()
  ) {
    throw new Error(
      'The secure download authorization has already expired.',
    )
  }

  if (
    !authorization.fileName.trim() ||
    !authorization.contentType.trim() ||
    authorization.fileSizeBytes < 1 ||
    !Number.isSafeInteger(
      authorization.fileSizeBytes,
    ) ||
    !/^[a-f0-9]{64}$/.test(
      authorization.sha256Hash,
    )
  ) {
    throw new Error(
      'The secure download authorization is incomplete.',
    )
  }

  return url
}

function downloadFileName(
  fileName: string,
  contentType: string,
) {
  const rawLeaf =
    fileName
      .split(/[\\/]/)
      .pop()
      ?.trim() ||
    'evidence'
  const leaf = Array.from(rawLeaf)
    .filter(character => {
      const code = character.charCodeAt(0)
      return code > 31 && code !== 127
    })
    .join('') || 'evidence'

  if (
    contentType.toLowerCase() ===
      'image/png' &&
    !leaf.toLowerCase().endsWith('.png')
  ) {
    return `${leaf.replace(/\.[^.]+$/, '')}.png`
  }

  return leaf
}

async function responseFor(
  authorization: AuthorizedEvidenceFile,
  signal?: AbortSignal,
) {
  const url = validatedTransfer(
    authorization,
  )

  const response = await fetch(
    url.toString(),
    {
      method: 'GET',
      headers:
        authorization.requiredHeaders,
      credentials: 'omit',
      cache: 'no-store',
      redirect: 'follow',
      referrerPolicy: 'no-referrer',
      signal,
    },
  )

  if (!response.ok || !response.body) {
    throw new Error(
      `Storage download failed with HTTP ${response.status}.`,
    )
  }

  return response
}

function hex(
  bytes: ArrayBuffer,
) {
  return Array.from(
    new Uint8Array(bytes),
  )
    .map(value =>
      value.toString(16).padStart(2, '0'),
    )
    .join('')
}

export async function
  fetchAuthorizedEvidenceBlob(
    authorization: AuthorizedEvidenceFile,
    signal?: AbortSignal,
  ) {
  if (
    authorization.fileSizeBytes >
      maximumBufferedDownloadBytes
  ) {
    throw new Error(
      'This evidence is too large for in-page viewing or direct browser download.',
    )
  }

  const response = await responseFor(
    authorization,
    signal,
  )

  const content =
    await response.arrayBuffer()

  if (
    content.byteLength !==
      authorization.fileSizeBytes
  ) {
    throw new Error(
      'The downloaded evidence size does not match its immutable record.',
    )
  }

  if (
    typeof crypto === 'undefined' ||
    !crypto.subtle
  ) {
    throw new Error(
      'This browser cannot verify the downloaded evidence.',
    )
  }

  const sha256 = hex(
    await crypto.subtle.digest(
      'SHA-256',
      content,
    ),
  )

  if (
    sha256 !==
      authorization.sha256Hash
        .toLowerCase()
  ) {
    throw new Error(
      'The downloaded evidence does not match its immutable record.',
    )
  }

  return new Blob(
    [content],
    {
      type:
        authorization.contentType,
    },
  )
}

function triggerBrowserDownload(
  blob: Blob,
  fileName: string,
) {
  const objectUrl =
    URL.createObjectURL(blob)
  const anchor =
    document.createElement('a')

  anchor.href = objectUrl
  anchor.download = fileName
  anchor.rel = 'noopener'
  anchor.style.display = 'none'

  document.body.appendChild(anchor)
  anchor.click()
  anchor.remove()

  window.setTimeout(
    () => URL.revokeObjectURL(objectUrl),
    0,
  )
}

async function streamLargeDownload(
  authorization: AuthorizedEvidenceFile,
  signal?: AbortSignal,
) {
  const picker =
    (
      window as
        WindowWithSavePicker
    ).showSaveFilePicker

  if (!picker) {
    throw new Error(
      'This evidence is too large for direct browser download. Use a supported Chromium-based browser to select a destination.',
    )
  }

  const handle = await picker({
    suggestedName:
      downloadFileName(
        authorization.fileName,
        authorization.contentType,
      ),
  })
  const writable =
    await handle.createWritable()
  let written = 0

  try {
    const response = await responseFor(
      authorization,
      signal,
    )
    const body = response.body

    if (!body) {
      throw new Error(
        'The storage provider did not return downloadable evidence.',
      )
    }

    const reader = body.getReader()

    while (true) {
      const { done, value } =
        await reader.read()

      if (done) break

      if (value) {
        written += value.byteLength

        if (
          written >
            authorization.fileSizeBytes
        ) {
          throw new Error(
            'The downloaded evidence exceeded its immutable size.',
          )
        }

        await writable.write(value)
      }
    }

    if (
      written !==
        authorization.fileSizeBytes
    ) {
      throw new Error(
        'The downloaded evidence size does not match its immutable record.',
      )
    }

    await writable.close()
  } catch (caught) {
    await writable
      .abort(caught)
      .catch(() => undefined)

    throw caught
  }
}

export async function
  executeAuthorizedDownload(
    authorization: AuthorizedEvidenceFile,
    signal?: AbortSignal,
  ) {
  validatedTransfer(authorization)

  if (
    authorization.fileSizeBytes <=
      maximumBufferedDownloadBytes
  ) {
    const blob =
      await fetchAuthorizedEvidenceBlob(
        authorization,
        signal,
      )

    signal?.throwIfAborted()
    triggerBrowserDownload(
      blob,
      downloadFileName(
        authorization.fileName,
        authorization.contentType,
      ),
    )

    return
  }

  await streamLargeDownload(
    authorization,
    signal,
  )
}
