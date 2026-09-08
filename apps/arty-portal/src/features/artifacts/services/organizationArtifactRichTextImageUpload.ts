import {
  abortOrganizationArtifactRichTextAsset,
  authorizeOrganizationArtifactRichTextAssetPart,
  completeOrganizationArtifactRichTextAsset,
  completeOrganizationArtifactRichTextAssetPart,
  refreshOrganizationArtifactRichTextAssetScan,
  startOrganizationArtifactRichTextAsset,
} from '../../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactRichTextAssetPartAuthorization,
  OrganizationArtifactRichTextAssetResult,
} from '../../../services/api/organizationArtifacts'

export type OrganizationArtifactRichTextImageUploadStage =
  | 'hashing'
  | 'starting'
  | 'uploading'
  | 'completing'
  | 'quarantined'
  | 'scanning'
  | 'released'
  | 'rejected'
  | 'failed'

export type OrganizationArtifactRichTextImageUploadProgress = {
  stage:
    OrganizationArtifactRichTextImageUploadStage
  completedBytes: number
  totalBytes: number
  partNumber?: number
  partCount?: number
  asset?:
    OrganizationArtifactRichTextAssetResult
}

export type UploadOrganizationArtifactRichTextImageOptions = {
  organizationId: string
  artifactId: string
  file: File
  operationId?: string
  signal?: AbortSignal
  onProgress?: (
    progress:
      OrganizationArtifactRichTextImageUploadProgress,
  ) => void
}

export type WaitForOrganizationArtifactRichTextImageReleaseOptions = {
  organizationId: string
  artifactId: string
  asset:
    OrganizationArtifactRichTextAssetResult
  pollIntervalMs?: number
  maximumRefreshAttempts?: number
  signal?: AbortSignal
  onProgress?: (
    progress:
      OrganizationArtifactRichTextImageUploadProgress,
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
      'Rich-text image upload was cancelled.',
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
      'This browser does not support the cryptographic API required for governed image uploads.',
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
      'Governed image uploads require HTTPS object storage.',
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
    OrganizationArtifactRichTextAssetPartAuthorization,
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
      `Governed image storage upload failed with HTTP ${response.status}.`,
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
    UploadOrganizationArtifactRichTextImageOptions,
  progress:
    OrganizationArtifactRichTextImageUploadProgress,
) {
  options.onProgress?.(
    progress,
  )
}

function emitReleaseProgress(
  options:
    WaitForOrganizationArtifactRichTextImageReleaseOptions,
  asset:
    OrganizationArtifactRichTextAssetResult,
) {
  let stage:
    OrganizationArtifactRichTextImageUploadStage =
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

export async function uploadOrganizationArtifactRichTextImage(
  options:
    UploadOrganizationArtifactRichTextImageOptions,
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
   * Do not hard-code the server's configurable 50 MB default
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
    OrganizationArtifactRichTextAssetResult |
    null =
      null

  try {
    asset =
      await startOrganizationArtifactRichTextAsset(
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
        `Rich-text image upload cannot continue from status ${asset.status}.`,
      )
    }

    if (
      asset.completedPartCount !==
        0 ||
      asset.completedBytes !==
        0
    ) {
      throw new Error(
        'A partially completed rich-text image operation cannot be safely resumed by this browser transport.',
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
        await authorizeOrganizationArtifactRichTextAssetPart(
          organizationId,
          artifactId,
          asset.assetId,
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
        await completeOrganizationArtifactRichTextAssetPart(
          organizationId,
          artifactId,
          asset.assetId,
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
      await completeOrganizationArtifactRichTextAsset(
        organizationId,
        artifactId,
        asset.assetId,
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
        await abortOrganizationArtifactRichTextAsset(
          organizationId,
          artifactId,
          asset.assetId,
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
            'Rich-text image security verification was cancelled.',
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
            'Rich-text image security verification was cancelled.',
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

export async function waitForOrganizationArtifactRichTextImageSecurityRelease(
  options:
    WaitForOrganizationArtifactRichTextImageReleaseOptions,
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
      await refreshOrganizationArtifactRichTextAssetScan(
        options.organizationId,
        options.artifactId,
        current.assetId,
      )

    emitReleaseProgress(
      options,
      current,
    )
  }

  return current
}
