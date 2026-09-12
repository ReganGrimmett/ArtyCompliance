import type {
  FrameworkImportRequest,
  FrameworkNodeInput,
  FrameworkScoringProfileInput,
  FrameworkScoringRuleInput,
} from '../../../../services/api/frameworks'

const maximumImportBytes =
  10 *
  1024 *
  1024

const maximumNodes =
  10000

type JsonObject =
  Record<
    string,
    unknown
  >

function asObject(
  value: unknown,
  label: string,
): JsonObject {
  if (
    !value ||
    typeof value !==
      'object' ||
    Array.isArray(
      value,
    )
  ) {
    throw new Error(
      `${label} must be a JSON object.`,
    )
  }

  return value as JsonObject
}

function requiredString(
  value: unknown,
  label: string,
) {
  if (
    typeof value !==
      'string' ||
    !value.trim()
  ) {
    throw new Error(
      `${label} is required.`,
    )
  }

  return value.trim()
}

function optionalString(
  value: unknown,
  label: string,
): string | null {
  if (
    value ===
      undefined ||
    value ===
      null ||
    value ===
      ''
  ) {
    return null
  }

  if (
    typeof value !==
    'string'
  ) {
    throw new Error(
      `${label} must be text or null.`,
    )
  }

  return value.trim() ||
    null
}

function optionalBoolean(
  value: unknown,
  fallback: boolean,
  label: string,
) {
  if (
    value ===
    undefined
  ) {
    return fallback
  }

  if (
    typeof value !==
    'boolean'
  ) {
    throw new Error(
      `${label} must be true or false.`,
    )
  }

  return value
}

function numericValue(
  value: unknown,
  fallback: number,
  label: string,
) {
  if (
    value ===
    undefined
  ) {
    return fallback
  }

  if (
    typeof value !==
      'number' ||
    !Number.isFinite(
      value,
    )
  ) {
    throw new Error(
      `${label} must be a finite number.`,
    )
  }

  return value
}

function parseNode(
  value: unknown,
  index: number,
): FrameworkNodeInput {
  const node =
    asObject(
      value,
      `nodes[${index}]`,
    )

  const logicalNodeId =
    optionalString(
      node.logicalNodeId,
      `nodes[${index}].logicalNodeId`,
    )

  return {
    key:
      requiredString(
        node.key,
        `nodes[${index}].key`,
      ),

    parentKey:
      optionalString(
        node.parentKey,
        `nodes[${index}].parentKey`,
      ),

    canonicalType:
      requiredString(
        node.canonicalType,
        `nodes[${index}].canonicalType`,
      ),

    displayType:
      requiredString(
        node.displayType,
        `nodes[${index}].displayType`,
      ),

    code:
      requiredString(
        node.code,
        `nodes[${index}].code`,
      ),

    title:
      requiredString(
        node.title,
        `nodes[${index}].title`,
      ),

    description:
      optionalString(
        node.description,
        `nodes[${index}].description`,
      ),

    guidance:
      optionalString(
        node.guidance,
        `nodes[${index}].guidance`,
      ),

    sortOrder:
      numericValue(
        node.sortOrder,
        index,
        `nodes[${index}].sortOrder`,
      ),

    isAssessable:
      optionalBoolean(
        node.isAssessable,
        false,
        `nodes[${index}].isAssessable`,
      ),

    isScoreBearing:
      optionalBoolean(
        node.isScoreBearing,
        false,
        `nodes[${index}].isScoreBearing`,
      ),

    inheritanceAllowed:
      optionalBoolean(
        node.inheritanceAllowed,
        false,
        `nodes[${index}].inheritanceAllowed`,
      ),

    isSupplemental:
      optionalBoolean(
        node.isSupplemental,
        false,
        `nodes[${index}].isSupplemental`,
      ),

    logicalNodeId,

    allowNotApplicable:
      optionalBoolean(
        node.allowNotApplicable,
        false,
        `nodes[${index}].allowNotApplicable`,
      ),

    rollupFromChildren:
      optionalBoolean(
        node.rollupFromChildren,
        true,
        `nodes[${index}].rollupFromChildren`,
      ),
  }
}

function parseRule(
  value: unknown,
  index: number,
): FrameworkScoringRuleInput {
  const rule =
    asObject(
      value,
      `scoringProfile.rules[${index}]`,
    )

  return {
    nodeKey:
      requiredString(
        rule.nodeKey,
        `scoringProfile.rules[${index}].nodeKey`,
      ),

    metDelta:
      numericValue(
        rule.metDelta,
        0,
        `scoringProfile.rules[${index}].metDelta`,
      ),

    notMetDelta:
      numericValue(
        rule.notMetDelta,
        0,
        `scoringProfile.rules[${index}].notMetDelta`,
      ),

    needsEvidenceDelta:
      numericValue(
        rule.needsEvidenceDelta,
        0,
        `scoringProfile.rules[${index}].needsEvidenceDelta`,
      ),

    notApplicableDelta:
      numericValue(
        rule.notApplicableDelta,
        0,
        `scoringProfile.rules[${index}].notApplicableDelta`,
      ),

    isRequiredForCompletion:
      optionalBoolean(
        rule.isRequiredForCompletion,
        false,
        `scoringProfile.rules[${index}].isRequiredForCompletion`,
      ),
  }
}

function parseScoringProfile(
  value: unknown,
): FrameworkScoringProfileInput | null {
  if (
    value ===
      undefined ||
    value ===
      null
  ) {
    return null
  }

  const profile =
    asObject(
      value,
      'scoringProfile',
    )

  const rulesValue =
    profile.rules ??
    []

  if (
    !Array.isArray(
      rulesValue,
    )
  ) {
    throw new Error(
      'scoringProfile.rules must be an array.',
    )
  }

  return {
    name:
      optionalString(
        profile.name,
        'scoringProfile.name',
      ) ??
      'No scoring',

    method:
      optionalString(
        profile.method,
        'scoringProfile.method',
      ) ??
      'None',

    presetKey:
      optionalString(
        profile.presetKey,
        'scoringProfile.presetKey',
      ),

    initialScore:
      numericValue(
        profile.initialScore,
        0,
        'scoringProfile.initialScore',
      ),

    allowNegativeScores:
      optionalBoolean(
        profile.allowNegativeScores,
        false,
        'scoringProfile.allowNegativeScores',
      ),

    minimumScore:
      profile.minimumScore ===
        null ||
      profile.minimumScore ===
        undefined
        ? null
        : numericValue(
            profile.minimumScore,
            0,
            'scoringProfile.minimumScore',
          ),

    maximumScore:
      profile.maximumScore ===
        null ||
      profile.maximumScore ===
        undefined
        ? null
        : numericValue(
            profile.maximumScore,
            0,
            'scoringProfile.maximumScore',
          ),

    rules:
      rulesValue.map(
        parseRule,
      ),
  }
}

export function parseFrameworkImportText(
  text: string,
): FrameworkImportRequest {
  let parsed:
    unknown

  try {
    parsed =
      JSON.parse(
        text,
      )
  }
  catch {
    throw new Error(
      'The selected file is not valid JSON.',
    )
  }

  const root =
    asObject(
      parsed,
      'Framework import',
    )

  if (
    !Array.isArray(
      root.nodes,
    )
  ) {
    throw new Error(
      'nodes must be an array.',
    )
  }

  if (
    root.nodes.length ===
    0
  ) {
    throw new Error(
      'The imported Framework must contain at least one hierarchy node.',
    )
  }

  if (
    root.nodes.length >
    maximumNodes
  ) {
    throw new Error(
      `The imported Framework cannot contain more than ${maximumNodes.toLocaleString()} nodes.`,
    )
  }

  let terminologyJson:
    string |
    null

  if (
    root.terminologyJson ===
      undefined ||
    root.terminologyJson ===
      null
  ) {
    terminologyJson =
      null
  }
  else if (
    typeof root.terminologyJson ===
    'string'
  ) {
    terminologyJson =
      root.terminologyJson.trim() ||
      null
  }
  else {
    terminologyJson =
      JSON.stringify(
        root.terminologyJson,
      )
  }

  return {
    code:
      requiredString(
        root.code,
        'code',
      ),

    name:
      requiredString(
        root.name,
        'name',
      ),

    description:
      optionalString(
        root.description,
        'description',
      ),

    versionLabel:
      requiredString(
        root.versionLabel,
        'versionLabel',
      ),

    revision:
      requiredString(
        root.revision,
        'revision',
      ),

    level:
      optionalString(
        root.level,
        'level',
      ),

    profile:
      optionalString(
        root.profile,
        'profile',
      ),

    terminologyJson,

    nodes:
      root.nodes.map(
        parseNode,
      ),

    scoringProfile:
      parseScoringProfile(
        root.scoringProfile,
      ),
  }
}

export async function readFrameworkImportFile(
  file: File,
) {
  if (
    !file.name
      .toLowerCase()
      .endsWith(
        '.json',
      )
  ) {
    throw new Error(
      'Framework imports currently require an Arty JSON Framework file.',
    )
  }

  if (
    file.size ===
    0
  ) {
    throw new Error(
      'The selected Framework import file is empty.',
    )
  }

  if (
    file.size >
    maximumImportBytes
  ) {
    throw new Error(
      'Framework import files cannot exceed 10 MB.',
    )
  }

  return parseFrameworkImportText(
    await file.text(),
  )
}

export const frameworkImportTemplate:
  FrameworkImportRequest = {
    code:
      'CUSTOM-FRAMEWORK',

    name:
      'Custom Framework',

    description:
      'Organization-authored Framework imported into Arty.',

    versionLabel:
      '1.0',

    revision:
      '1',

    level:
      null,

    profile:
      null,

    terminologyJson:
      null,

    nodes: [
      {
        key:
          'control-1',

        parentKey:
          null,

        canonicalType:
          'Requirement',

        displayType:
          'Control',

        code:
          'CTRL-1',

        title:
          'Example Control',

        description:
          'Replace this example with the authoritative requirement text.',

        guidance:
          null,

        sortOrder:
          0,

        isAssessable:
          true,

        isScoreBearing:
          false,

        inheritanceAllowed:
          false,

        isSupplemental:
          false,

        logicalNodeId:
          null,

        allowNotApplicable:
          false,

        rollupFromChildren:
          true,
      },
    ],

    scoringProfile:
      null,
  }