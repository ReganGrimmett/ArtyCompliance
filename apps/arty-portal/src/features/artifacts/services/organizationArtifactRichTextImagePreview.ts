import {
  authorizeOrganizationArtifactRichTextAssetPreview,
} from '../../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactRichTextAssetPreviewAuthorization,
} from '../../../services/api/organizationArtifacts'

export type OrganizationArtifactRichTextImagePreview = {
  blob: Blob
  width: number
  height: number
  sha256: string
}

const previewContentType =
  'image/webp'

const prohibitedHeaders =
  new Set([
    'authorization',
    'cookie',
    'proxy-authorization',
  ])

const sha256Pattern =
  /^[a-f0-9]{64}$/

function validatePreviewUri(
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
      'Object storage returned an invalid optimized image URL.',
    )
  }

  const loopback =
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
      loopback
    )
  ) {
    throw new Error(
      'Optimized governed image previews require HTTPS object storage.',
    )
  }

  if (
    uri.username ||
    uri.password
  ) {
    throw new Error(
      'Optimized governed image URLs cannot contain embedded credentials.',
    )
  }

  return uri
}

function validatePreviewAuthorization(
  authorization:
    OrganizationArtifactRichTextAssetPreviewAuthorization,
) {
  const expiresAt =
    Date.parse(
      authorization.expiresAtUtc,
    )

  if (
    !Number.isFinite(
      expiresAt,
    ) ||
    expiresAt <=
      Date.now()
  ) {
    throw new Error(
      'Optimized governed image authorization is expired or invalid.',
    )
  }

  if (
    authorization.contentType
      .trim()
      .toLowerCase() !==
      previewContentType
  ) {
    throw new Error(
      'Optimized governed image authorization returned an unsupported content type.',
    )
  }

  if (
    authorization.fileSizeBytes <=
      0 ||
    authorization.width <=
      0 ||
    authorization.height <=
      0
  ) {
    throw new Error(
      'Optimized governed image authorization returned invalid dimensions or size.',
    )
  }

  if (
    !sha256Pattern.test(
      authorization.sha256
        .trim()
        .toLowerCase(),
    )
  ) {
    throw new Error(
      'Optimized governed image authorization returned invalid integrity metadata.',
    )
  }
}

function governedPreviewHeaders(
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
      name
        .trim()
        .toLowerCase()

    if (
      !normalizedName ||
      prohibitedHeaders.has(
        normalizedName,
      )
    ) {
      throw new Error(
        `Object storage requested a prohibited optimized image header: ${name}`,
      )
    }

    if (
      typeof value !==
        'string'
    ) {
      throw new Error(
        'Object storage returned an invalid optimized image header.',
      )
    }

    headers.set(
      name,
      value,
    )
  }

  return headers
}

async function sha256Hex(
  blob: Blob,
) {
  if (
    typeof crypto ===
      'undefined' ||
    !crypto.subtle
  ) {
    throw new Error(
      'This browser does not support the cryptographic API required to verify governed image previews.',
    )
  }

  const digest =
    await crypto.subtle.digest(
      'SHA-256',
      await blob.arrayBuffer(),
    )

  return Array.from(
    new Uint8Array(
      digest,
    ),
  )
    .map(
      value =>
        value
          .toString(
            16,
          )
          .padStart(
            2,
            '0',
          ),
    )
    .join('')
}

export async function loadOrganizationArtifactRichTextImagePreview(
  organizationId: string,
  artifactId: string,
  assetId: string,
  signal?: AbortSignal,
): Promise<
  OrganizationArtifactRichTextImagePreview
> {
  const authorization =
    await authorizeOrganizationArtifactRichTextAssetPreview(
      organizationId,
      artifactId,
      assetId,
    )

  validatePreviewAuthorization(
    authorization,
  )

  const uri =
    validatePreviewUri(
      authorization.downloadUri,
    )

  const response =
    await fetch(
      uri,
      {
        method:
          'GET',
        headers:
          governedPreviewHeaders(
            authorization.requiredHeaders,
          ),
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
      `Optimized governed image retrieval failed with HTTP ${response.status}.`,
    )
  }

  const responseContentType =
    response.headers
      .get(
        'Content-Type',
      )
      ?.split(
        ';',
        1,
      )[0]
      ?.trim()
      .toLowerCase()

  if (
    responseContentType !==
      previewContentType
  ) {
    throw new Error(
      'Optimized governed image response content type does not match its authorization.',
    )
  }

  const blob =
    await response.blob()

  if (
    blob.size !==
      authorization.fileSizeBytes
  ) {
    throw new Error(
      'Optimized governed image response size does not match its authorization.',
    )
  }

  const actualSha256 =
    await sha256Hex(
      blob,
    )

  const expectedSha256 =
    authorization.sha256
      .trim()
      .toLowerCase()

  if (
    actualSha256 !==
      expectedSha256
  ) {
    throw new Error(
      'Optimized governed image response failed SHA-256 verification.',
    )
  }

  return {
    blob,
    width:
      authorization.width,
    height:
      authorization.height,
    sha256:
      expectedSha256,
  }
}
