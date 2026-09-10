import {
  authorizeOrganizationArtifactRichTextAttachmentView,
  getOrganizationArtifactRichTextAttachment,
} from '../../../services/api/organizationArtifacts'

const allowedAttachmentTypes =
  new Map([
    [
      'application/pdf',
      'pdf',
    ],
    [
      'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
      'docx',
    ],
    [
      'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
      'xlsx',
    ],
    [
      'application/vnd.openxmlformats-officedocument.presentationml.presentation',
      'pptx',
    ],
  ])

const prohibitedHeaders =
  new Set([
    'authorization',
    'cookie',
    'proxy-authorization',
  ])

const sha256Pattern =
  /^[a-f0-9]{64}$/

const prohibitedAttachmentFileNameCharacters =
  new Set([
    '<',
    '>',
    ':',
    '"',
    '/',
    '\\',
    '|',
    '?',
    '*',
  ])

function normalizedContentType(
  value: string,
) {
  return value
    .split(
      ';',
      1,
    )[0]
    ?.trim()
    .toLowerCase() ??
    ''
}

function validateDownloadUri(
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
      'Object storage returned an invalid governed attachment URL.',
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
      'Governed attachment downloads require HTTPS object storage.',
    )
  }

  if (
    uri.username ||
    uri.password ||
    uri.hash
  ) {
    throw new Error(
      'Governed attachment URLs cannot contain embedded credentials or fragments.',
    )
  }

  return uri
}

function governedDownloadHeaders(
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
        `Object storage requested a prohibited governed attachment header: ${name}`,
      )
    }

    if (
      typeof value !==
        'string'
    ) {
      throw new Error(
        'Object storage returned an invalid governed attachment header.',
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
      'This browser does not support the cryptographic API required to verify governed attachments.',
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

function safeAttachmentFileName(
  value: string,
  contentType: string,
) {
  const extension =
    allowedAttachmentTypes.get(
      contentType,
    ) ??
    'bin'

  let normalized =
    Array.from(
      value,
    )
      .map(
        character => {
          const codePoint =
            character.codePointAt(
              0,
            ) ??
            0

          return (
            codePoint < 32 ||
            codePoint ===
              127 ||
            prohibitedAttachmentFileNameCharacters.has(
              character,
            )
              ? '_'
              : character
          )
        },
      )
      .join('')
      .replace(
        /[.\s]+$/g,
        '',
      )
      .trim()
      .slice(
        0,
        180,
      )

  if (!normalized) {
    normalized =
      `attachment.${extension}`
  }

  if (
    !normalized
      .toLowerCase()
      .endsWith(
        `.${extension}`,
      )
  ) {
    normalized =
      `${normalized}.${extension}`
  }

  return normalized
}

export async function downloadOrganizationArtifactRichTextAttachment(
  organizationId: string,
  artifactId: string,
  attachmentId: string,
  signal?: AbortSignal,
) {
  const metadata =
    await getOrganizationArtifactRichTextAttachment(
      organizationId,
      artifactId,
      attachmentId,
      signal,
    )

  if (
    metadata.attachmentId !==
      attachmentId ||
    metadata.artifactId !==
      artifactId ||
    metadata.status !==
      'Released' ||
    metadata.securityState !==
      'Released' ||
    metadata.scanStatus !==
      'Clean' ||
    !metadata.signatureVerified ||
    !metadata.releasedAtUtc
  ) {
    throw new Error(
      'The governed attachment is not currently released for download.',
    )
  }

  const metadataContentType =
    normalizedContentType(
      metadata.contentType,
    )

  if (
    !allowedAttachmentTypes.has(
      metadataContentType,
    ) ||
    metadata.fileSizeBytes <=
      0 ||
    !sha256Pattern.test(
      metadata.sha256
        .trim()
        .toLowerCase(),
    )
  ) {
    throw new Error(
      'The governed attachment has invalid released metadata.',
    )
  }

  const authorization =
    await authorizeOrganizationArtifactRichTextAttachmentView(
      organizationId,
      artifactId,
      attachmentId,
      signal,
    )

  const authorizationContentType =
    normalizedContentType(
      authorization.contentType,
    )

  const expiresAt =
    Date.parse(
      authorization.expiresAtUtc,
    )

  if (
    authorization.attachmentId !==
      attachmentId ||
    authorization.artifactId !==
      artifactId ||
    !Number.isFinite(
      expiresAt,
    ) ||
    expiresAt <=
      Date.now() ||
    authorization.fileSizeBytes !==
      metadata.fileSizeBytes ||
    authorizationContentType !==
      metadataContentType ||
    authorization.sha256
      .trim()
      .toLowerCase() !==
      metadata.sha256
        .trim()
        .toLowerCase()
  ) {
    throw new Error(
      'Governed attachment download authorization does not match the released attachment.',
    )
  }

  const uri =
    validateDownloadUri(
      authorization.downloadUri,
    )

  const response =
    await fetch(
      uri,
      {
        method:
          'GET',
        headers:
          governedDownloadHeaders(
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
      `Governed attachment retrieval failed with HTTP ${response.status}.`,
    )
  }

  const responseContentType =
    normalizedContentType(
      response.headers.get(
        'Content-Type',
      ) ??
      '',
    )

  if (
    responseContentType !==
      metadataContentType ||
    !allowedAttachmentTypes.has(
      responseContentType,
    )
  ) {
    throw new Error(
      'Governed attachment response content type does not match its released authorization.',
    )
  }

  const blob =
    await response.blob()

  if (
    blob.size !==
      metadata.fileSizeBytes
  ) {
    throw new Error(
      'Governed attachment response size does not match its released authorization.',
    )
  }

  const actualSha256 =
    await sha256Hex(
      blob,
    )

  if (
    actualSha256 !==
      metadata.sha256
        .trim()
        .toLowerCase()
  ) {
    throw new Error(
      'Governed attachment response failed SHA-256 verification.',
    )
  }

  const objectUrl =
    URL.createObjectURL(
      blob,
    )

  try {
    const anchor =
      document.createElement(
        'a',
      )

    anchor.href =
      objectUrl

    anchor.download =
      safeAttachmentFileName(
        metadata.fileName,
        metadataContentType,
      )

    anchor.rel =
      'noopener'

    anchor.style.display =
      'none'

    document.body.append(
      anchor,
    )

    anchor.click()
    anchor.remove()
  } finally {
    URL.revokeObjectURL(
      objectUrl,
    )
  }
}
