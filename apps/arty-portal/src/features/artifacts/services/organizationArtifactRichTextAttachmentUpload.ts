import {
  abortOrganizationArtifactRichTextAttachment,
  authorizeOrganizationArtifactRichTextAttachmentPart,
  completeOrganizationArtifactRichTextAttachment,
  completeOrganizationArtifactRichTextAttachmentPart,
  refreshOrganizationArtifactRichTextAttachmentScan,
  startOrganizationArtifactRichTextAttachment,
} from '../../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactRichTextAttachmentPartAuthorization,
  OrganizationArtifactRichTextAttachmentResult,
} from '../../../services/api/organizationArtifacts'

export type OrganizationArtifactRichTextAttachmentUploadStage =
  | 'hashing'
  | 'starting'
  | 'uploading'
  | 'completing'
  | 'quarantined'
  | 'scanning'
  | 'released'
  | 'rejected'
  | 'failed'

export type OrganizationArtifactRichTextAttachmentUploadProgress = {
  stage:
    OrganizationArtifactRichTextAttachmentUploadStage
  completedBytes: number
  totalBytes: number
  partNumber?: number
  partCount?: number
  asset?:
    OrganizationArtifactRichTextAttachmentResult
}

export type UploadOrganizationArtifactRichTextAttachmentOptions = {
  organizationId: string
  artifactId: string
  file: File
  operationId?: string
  signal?: AbortSignal
  onProgress?: (
    progress:
      OrganizationArtifactRichTextAttachmentUploadProgress,
  ) => void
}

export type WaitForOrganizationArtifactRichTextAttachmentReleaseOptions = {
  organizationId: string
  artifactId: string
  asset:
    OrganizationArtifactRichTextAttachmentResult
  pollIntervalMs?: number
  maximumRefreshAttempts?: number
  signal?: AbortSignal
  onProgress?: (
    progress:
      OrganizationArtifactRichTextAttachmentUploadProgress,
  ) => void
}

const prohibitedStorageHeaders =
  new Set([
    'authorization',
    'cookie',
    'proxy-authorization',
  ])

function throwIfAborted(
  signal?: AbortSignal,
) {
  if (signal?.aborted) {
    throw new Error(
      'Rich-text attachment upload was cancelled.',
    )
  }
}

function requireBrowserCrypto() {
  if (
    typeof crypto ===
      'undefined' ||
    !crypto.subtle
  ) {
    throw new Error(
      'This browser does not support the cryptographic API required for governed attachment uploads.',
    )
  }
}

function createOperationId() {
  requireBrowserCrypto()

  if (
    typeof crypto.randomUUID !==
      'function'
  ) {
    throw new Error(
      'This browser does not support secure upload operation identifiers.',
    )
  }

  return crypto.randomUUID()
}

function validateStorageUri(
  value: string,
) {
  let uri: URL

  try {
    uri =
      new URL(
        value,
      )
  } catch {
    throw new Error(
      'Object storage returned an invalid upload URL.',
    )
  }

  const isLoopback =
    uri.hostname ===
      'localhost' ||
    uri.hostname ===
      '127.0.0.1' ||
    uri.hostname ===
      '[::1]'

  if (
    uri.protocol !==
      'https:' &&
    !(
      uri.protocol ===
        'http:' &&
      isLoopback
    )
  ) {
    throw new Error(
      'Governed attachment uploads require HTTPS object storage.',
    )
  }

  if (
    uri.username ||
    uri.password
  ) {
    throw new Error(
      'Object storage upload URLs cannot contain embedded credentials.',
    )
  }

  return uri
}

function governedStorageHeaders(
  requiredHeaders:
    Record<string, string>,
) {
  const headers =
    new Headers()

  for (
    const [
      name,
      value,
    ]
    of Object.entries(
      requiredHeaders,
    )
  ) {
    const normalizedName =
      name.trim()
        .toLowerCase()

    if (
      !normalizedName ||
      prohibitedStorageHeaders.has(
        normalizedName,
      )
    ) {
      throw new Error(
        `Object storage requested a prohibited upload header: ${name}`,
      )
    }

    if (
      typeof value !==
        'string'
    ) {
      throw new Error(
        'Object storage returned an invalid upload header.',
      )
    }

    headers.set(
      name,
      value,
    )
  }

  return headers
}

export async function sha256Hex(
  content: Blob,
) {
  requireBrowserCrypto()

  const bytes =
    await content.arrayBuffer()

  const digest =
    await crypto.subtle.digest(
      'SHA-256',
      bytes,
    )

  return Array.from(
    new Uint8Array(
      digest,
    ),
  )
    .map(
      value =>
        value
          .toString(16)
          .padStart(
            2,
            '0',
          ),
    )
    .join('')
}

export async function putAuthorizedRichTextImagePart(
  authorization:
    OrganizationArtifactRichTextAttachmentPartAuthorization,
  part: Blob,
  signal?: AbortSignal,
) {
  throwIfAborted(
    signal,
  )

  const uri =
    validateStorageUri(
      authorization.uploadUri,
    )

  const response =
    await fetch(
      uri,
      {
        method:
          'PUT',
        headers:
          governedStorageHeaders(
            authorization.requiredHeaders,
          ),
        body:
          part,
        credentials:
          'omit',
        redirect:
          'error',
        cache:
          'no-store',
        signal,
      },
    )

  if (!response.ok) {
    throw new Error(
      `Governed attachment storage upload failed with HTTP ${response.status}.`,
    )
  }

  const providerETag =
    response.headers
      .get(
        'ETag',
      )
      ?.trim()

  if (!providerETag) {
    throw new Error(
      'Object storage did not expose the required ETag response header. Storage CORS must expose ETag.',
    )
  }

  return providerETag
}

function emitProgress(
  options:
    UploadOrganizationArtifactRichTextAttachmentOptions,
  progress:
    OrganizationArtifactRichTextAttachmentUploadProgress,
) {
  options.onProgress?.(
    progress,
  )
}

function emitReleaseProgress(
  options:
    WaitForOrganizationArtifactRichTextAttachmentReleaseOptions,
  asset:
    OrganizationArtifactRichTextAttachmentResult,
) {
  let stage:
    OrganizationArtifactRichTextAttachmentUploadStage =
      'quarantined'

  if (
    asset.status ===
      'Released'
  ) {
    stage =
      'released'
  } else if (
    asset.status ===
      'Rejected'
  ) {
    stage =
      'rejected'
  } else if (
    asset.scanStatus ===
      'Running'
  ) {
    stage =
      'scanning'
  }

  options.onProgress?.({
    stage,
    completedBytes:
      asset.completedBytes,
    totalBytes:
      asset.fileSizeBytes,
    asset,
  })
}

export async function uploadOrganizationArtifactRichTextAttachment(
  options:
    UploadOrganizationArtifactRichTextAttachmentOptions,
) {
  const {
    organizationId,
    artifactId,
    file,
    signal,
  } =
    options

  throwIfAborted(
    signal,
  )

  if (
    !file ||
    file.size <= 0
  ) {
    throw new Error(
      'Select a non-empty image file.',
    )
  }

  /*
   * Do not hard-code the server's configured attachment maximum
   * here. The API remains authoritative for deployment-specific
   * limits. The editor can add a limits projection separately.
   */
  emitProgress(
    options,
    {
      stage:
        'hashing',
      completedBytes:
        0,
      totalBytes:
        file.size,
    },
  )

  const expectedSha256 =
    await sha256Hex(
      file,
    )

  throwIfAborted(
    signal,
  )

  emitProgress(
    options,
    {
      stage:
        'starting',
      completedBytes:
        0,
      totalBytes:
        file.size,
    },
  )

  let asset:
    OrganizationArtifactRichTextAttachmentResult |
    null =
      null

  try {
    asset =
      await startOrganizationArtifactRichTextAttachment(
        organizationId,
        artifactId,
        {
          operationId:
            options.operationId ??
            createOperationId(),
          fileName:
            file.name,
          contentType:
            file.type,
          fileSizeBytes:
            file.size,
          expectedSha256,
        },
      )

    if (
      asset.status ===
        'Released' ||
      asset.status ===
        'Rejected' ||
      asset.status ===
        'Quarantined'
    ) {
      return asset
    }

    if (
      asset.status !==
        'Uploading' &&
      asset.status !==
        'Created'
    ) {
      throw new Error(
        `Rich-text attachment upload cannot continue from status ${asset.status}.`,
      )
    }

    if (
      asset.completedPartCount !==
        0 ||
      asset.completedBytes !==
        0
    ) {
      throw new Error(
        'A partially completed rich-text attachment operation cannot be safely resumed by this browser transport.',
      )
    }

    if (
      asset.partCount <= 0 ||
      asset.partSizeBytes <= 0
    ) {
      throw new Error(
        'The server returned an invalid multipart upload plan.',
      )
    }

    for (
      let partNumber = 1;
      partNumber <=
        asset.partCount;
      partNumber += 1
    ) {
      throwIfAborted(
        signal,
      )

      const start =
        (partNumber - 1) *
        asset.partSizeBytes

      const end =
        Math.min(
          file.size,
          start +
            asset.partSizeBytes,
        )

      const part =
        file.slice(
          start,
          end,
          file.type,
        )

      if (
        part.size <= 0
      ) {
        throw new Error(
          `The server returned an invalid upload plan for part ${partNumber}.`,
        )
      }

      emitProgress(
        options,
        {
          stage:
            'uploading',
          completedBytes:
            start,
          totalBytes:
            file.size,
          partNumber,
          partCount:
            asset.partCount,
          asset,
        },
      )

      const authorization =
        await authorizeOrganizationArtifactRichTextAttachmentPart(
          organizationId,
          artifactId,
          asset.attachmentId,
          partNumber,
        )

      const [
        partSha256,
        providerETag,
      ] =
        await Promise.all([
          sha256Hex(
            part,
          ),
          putAuthorizedRichTextImagePart(
            authorization,
            part,
            signal,
          ),
        ])

      asset =
        await completeOrganizationArtifactRichTextAttachmentPart(
          organizationId,
          artifactId,
          asset.attachmentId,
          partNumber,
          {
            bytes:
              part.size,
            sha256:
              partSha256,
            providerETag,
          },
        )

      emitProgress(
        options,
        {
          stage:
            'uploading',
          completedBytes:
            asset.completedBytes,
          totalBytes:
            file.size,
          partNumber,
          partCount:
            asset.partCount,
          asset,
        },
      )
    }

    throwIfAborted(
      signal,
    )

    emitProgress(
      options,
      {
        stage:
          'completing',
        completedBytes:
          file.size,
        totalBytes:
          file.size,
        asset,
      },
    )

    asset =
      await completeOrganizationArtifactRichTextAttachment(
        organizationId,
        artifactId,
        asset.attachmentId,
        asset.concurrencyToken,
      )

    if (
      asset.status ===
        'Released'
    ) {
      emitProgress(
        options,
        {
          stage:
            'released',
          completedBytes:
            file.size,
          totalBytes:
            file.size,
          asset,
        },
      )
    } else if (
      asset.status ===
        'Rejected'
    ) {
      emitProgress(
        options,
        {
          stage:
            'rejected',
          completedBytes:
            file.size,
          totalBytes:
            file.size,
          asset,
        },
      )
    } else {
      emitProgress(
        options,
        {
          stage:
            asset.scanStatus ===
              'Running'
              ? 'scanning'
              : 'quarantined',
          completedBytes:
            file.size,
          totalBytes:
            file.size,
          asset,
        },
      )
    }

    return asset
  } catch (caught) {
    emitProgress(
      options,
      {
        stage:
          'failed',
        completedBytes:
          asset?.completedBytes ??
          0,
        totalBytes:
          file.size,
        asset:
          asset ??
          undefined,
      },
    )

    if (
      asset &&
      !asset.completedAtUtc &&
      asset.status !==
        'Aborted'
    ) {
      try {
        await abortOrganizationArtifactRichTextAttachment(
          organizationId,
          artifactId,
          asset.attachmentId,
          asset.concurrencyToken,
        )
      } catch {
        /*
         * Preserve the original transport failure. The server-side
         * upload session remains governed and expires fail-closed.
         */
      }
    }

    throw caught
  }
}

function delay(
  milliseconds: number,
  signal?: AbortSignal,
) {
  return new Promise<void>(
    (
      resolve,
      reject,
    ) => {
      if (signal?.aborted) {
        reject(
          new Error(
            'Rich-text attachment security verification was cancelled.',
          ),
        )

        return
      }

      const timer =
        globalThis.setTimeout(
          () => {
            signal?.removeEventListener(
              'abort',
              abort,
            )

            resolve()
          },
          milliseconds,
        )

      function abort() {
        globalThis.clearTimeout(
          timer,
        )

        reject(
          new Error(
            'Rich-text attachment security verification was cancelled.',
          ),
        )
      }

      signal?.addEventListener(
        'abort',
        abort,
        {
          once:
            true,
        },
      )
    },
  )
}

export async function waitForOrganizationArtifactRichTextAttachmentSecurityRelease(
  options:
    WaitForOrganizationArtifactRichTextAttachmentReleaseOptions,
) {
  let current =
    options.asset

  const pollIntervalMs =
    Math.max(
      250,
      options.pollIntervalMs ??
        1500,
    )

  const maximumRefreshAttempts =
    Math.max(
      1,
      options.maximumRefreshAttempts ??
        40,
    )

  emitReleaseProgress(
    options,
    current,
  )

  for (
    let attempt = 0;
    attempt <
      maximumRefreshAttempts;
    attempt += 1
  ) {
    throwIfAborted(
      options.signal,
    )

    if (
      current.status ===
        'Released' ||
      current.status ===
        'Rejected' ||
      current.scanStatus ===
        'Error'
    ) {
      return current
    }

    if (
      current.scanStatus !==
        'Running'
    ) {
      return current
    }

    await delay(
      pollIntervalMs,
      options.signal,
    )

    current =
      await refreshOrganizationArtifactRichTextAttachmentScan(
        options.organizationId,
        options.artifactId,
        current.attachmentId,
      )

    emitReleaseProgress(
      options,
      current,
    )
  }

  return current
}
