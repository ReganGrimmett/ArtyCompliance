type WritableDownload = {
  write:
    (
      data: Uint8Array,
    ) => Promise<void>

  close:
    () => Promise<void>

  abort:
    (
      reason?: unknown,
    ) => Promise<void>
}

type SaveFileHandle = {
  createWritable:
    () => Promise<WritableDownload>
}

type SaveFilePicker = (
  options: {
    suggestedName: string
  },
) => Promise<SaveFileHandle>

type WindowWithSavePicker =
  Window & {
    showSaveFilePicker?:
      SaveFilePicker
  }

export async function
  executeAuthorizedDownload(
    downloadUri: string,
    expiresAtUtc: string,
    requiredHeaders:
      Record<string, string>,
    fileName: string,
  ) {
  const url =
    new URL(
      downloadUri,
    )

  if (
    url.protocol !== 'https:'
  ) {
    throw new Error(
      'The storage provider returned an insecure download URL.',
    )
  }

  const expiresAt =
    new Date(
      expiresAtUtc,
    )

  if (
    Number.isNaN(
      expiresAt.getTime(),
    ) ||
    expiresAt.getTime() <=
      Date.now()
  ) {
    throw new Error(
      'The secure download authorization has already expired.',
    )
  }

  const headerEntries =
    Object.entries(
      requiredHeaders,
    )

  if (
    headerEntries.length === 0
  ) {
    const anchor =
      document.createElement(
        'a',
      )

    anchor.href =
      url.toString()

    anchor.target =
      '_blank'

    anchor.rel =
      'noopener noreferrer'

    anchor.download =
      fileName

    document.body.appendChild(
      anchor,
    )

    anchor.click()
    anchor.remove()

    return
  }

  const picker =
    (
      window as
        WindowWithSavePicker
    ).showSaveFilePicker

  if (!picker) {
    throw new Error(
      'This storage provider requires header-bound streaming. Use a supported Chromium-based browser for large secure downloads.',
    )
  }

  const handle =
    await picker({
      suggestedName:
        fileName,
    })

  const writable =
    await handle.createWritable()

  try {
    const response =
      await fetch(
        url.toString(),
        {
          method: 'GET',
          headers:
            requiredHeaders,
          credentials:
            'omit',
          cache:
            'no-store',
          redirect:
            'follow',
          referrerPolicy:
            'no-referrer',
        },
      )

    if (
      !response.ok ||
      !response.body
    ) {
      throw new Error(
        `Storage download failed with HTTP ${response.status}.`,
      )
    }

    const reader =
      response.body
        .getReader()

    while (true) {
      const {
        done,
        value,
      } =
        await reader.read()

      if (done) {
        break
      }

      if (value) {
        await writable.write(
          value,
        )
      }
    }

    await writable.close()
  } catch (caught) {
    await writable
      .abort(caught)
      .catch(() => undefined)

    throw caught
  }
}
