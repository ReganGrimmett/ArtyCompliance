const maximumArtifactDefinitionKeyLength =
  120

function normalizeArtifactDefinitionKeyBase(
  name: string,
) {
  const normalized =
    name
      .normalize('NFKD')
      .replace(
        /[\u0300-\u036f]/g,
        '',
      )
      .trim()
      .toLocaleLowerCase()
      .replace(
        /&/g,
        ' and ',
      )
      .replace(
        /[^a-z0-9]+/g,
        '_',
      )
      .replace(
        /^_+|_+$/g,
        '',
      )
      .replace(
        /_+/g,
        '_',
      )

  const candidate =
    normalized ||
    'artifact_definition'

  return candidate
    .slice(
      0,
      maximumArtifactDefinitionKeyLength,
    )
    .replace(
      /_+$/g,
      '',
    ) ||
    'artifact_definition'
}

export function deriveArtifactDefinitionKey(
  name: string,
  existingKeys:
    readonly string[] = [],
) {
  const base =
    normalizeArtifactDefinitionKeyBase(
      name,
    )

  const occupied =
    new Set(
      existingKeys.map(
        key =>
          key.toLocaleLowerCase(),
      ),
    )

  if (
    !occupied.has(
      base.toLocaleLowerCase(),
    )
  ) {
    return base
  }

  let sequence = 2

  while (true) {
    const suffix =
      `_${sequence}`

    const availableLength =
      maximumArtifactDefinitionKeyLength -
      suffix.length

    const candidateBase =
      base
        .slice(
          0,
          availableLength,
        )
        .replace(
          /_+$/g,
          '',
        )

    const candidate =
      `${candidateBase}${suffix}`

    if (
      !occupied.has(
        candidate
          .toLocaleLowerCase(),
      )
    ) {
      return candidate
    }

    sequence += 1
  }
}
