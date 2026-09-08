import {
  authorizeOrganizationArtifactRichTextAssetView,
} from '../../../services/api/organizationArtifacts'

import type {
  OrganizationArtifactRichTextAssetViewAuthorization,
} from '../../../services/api/organizationArtifacts'

const allowedImageTypes =
  new Set([
    'image/png',
    'image/jpeg',
    'image/webp',
  ])

const prohibitedHeaders =
  new Set([
    'authorization',
    'cookie',
    'proxy-authorization',
  ])

function validateViewUri(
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
      'Object storage returned an invalid governed image URL.',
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
      'Governed image rendering requires HTTPS object storage.',
    )
  }

  if (
    uri.username ||
    uri.password
  ) {
    throw new Error(
      'Governed image URLs cannot contain embedded credentials.',
    )
  }

  return uri
}

function validateAuthorization(
  authorization:
    OrganizationArtifactRichTextAssetViewAuthorization,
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
      'Governed image view authorization is expired or invalid.',
    )
  }

  if (
    !allowedImageTypes.has(
      authorization.contentType
        .trim()
        .toLowerCase(),
    )
  ) {
    throw new Error(
      'Governed image authorization returned an unsupported content type.',
    )
  }

  if (
    authorization.fileSizeBytes <=
      0
  ) {
    throw new Error(
      'Governed image authorization returned an invalid file size.',
    )
  }
}

function governedViewHeaders(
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
        `Object storage requested a prohibited governed image header: ${name}`,
      )
    }

    if (
      typeof value !==
        'string'
    ) {
      throw new Error(
        'Object storage returned an invalid governed image header.',
      )
    }

    headers.set(
      name,
      value,
    )
  }

  return headers
}

export async function loadOrganizationArtifactRichTextImageBlob(
  organizationId: string,
  artifactId: string,
  assetId: string,
  signal?: AbortSignal,
) {
  const authorization =
    await authorizeOrganizationArtifactRichTextAssetView(
      organizationId,
      artifactId,
      assetId,
    )

  validateAuthorization(
    authorization,
  )

  const uri =
    validateViewUri(
      authorization.downloadUri,
    )

  const response =
    await fetch(
      uri,
      {
        method:
          'GET',
        headers:
          governedViewHeaders(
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
      `Governed image retrieval failed with HTTP ${response.status}.`,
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

  const expectedContentType =
    authorization.contentType
      .trim()
      .toLowerCase()

  if (
    !responseContentType ||
    !allowedImageTypes.has(
      responseContentType,
    ) ||
    responseContentType !==
      expectedContentType
  ) {
    throw new Error(
      'Governed image response content type does not match its released authorization.',
    )
  }

  const blob =
    await response.blob()

  if (
    blob.size !==
      authorization.fileSizeBytes
  ) {
    throw new Error(
      'Governed image response size does not match its released authorization.',
    )
  }

  return blob
}
