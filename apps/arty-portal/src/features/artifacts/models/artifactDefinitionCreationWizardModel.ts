export type ArtifactCollectionMode =
  | "manual"
  | "automatic"


export type ArtifactDefinitionCreationIdentity = {

  name: string

  description: string

  artifactType: string

  owner?: string

}


export type ArtifactDefinitionCreationMapping = {

  frameworks: string[]

  controls: string[]

  objectives: string[]

}


export type ArtifactManualCollectionConfiguration = {

  instructions: string

  requiredMetadata: string

  reviewerGuidance: string

}


export type ArtifactAutomaticCollectionConfiguration = {

  target: string

  playwrightInstructions: string

  authentication: string

  validationRules: string

}


export type ArtifactDefinitionCollectionConfiguration = {

  mode: ArtifactCollectionMode

  manual: ArtifactManualCollectionConfiguration

  automatic: ArtifactAutomaticCollectionConfiguration

}


export type ArtifactDefinitionGovernanceConfiguration = {

  lifecycle: string

  reviewFrequency: string

  retention: string

}


export type ArtifactDefinitionCollectionSetup = {

  objective:string

  instructions:string

  notes:string

}


export type ArtifactDefinitionCreationDraft = {

  identity: ArtifactDefinitionCreationIdentity

  mappings: ArtifactDefinitionCreationMapping

  collection: ArtifactDefinitionCollectionConfiguration

  governance: ArtifactDefinitionGovernanceConfiguration

}


export const emptyArtifactDefinitionCreationDraft =
(): ArtifactDefinitionCreationDraft => ({

  identity: {

    name: "",

    description: "",

    artifactType: "",

  },


  mappings: {

    frameworks: [],

    controls: [],

    objectives: [],

  },


  collection: {

    mode: "manual",

    manual: {

      instructions: "",

      requiredMetadata: "",

      reviewerGuidance: "",

    },


    automatic: {

      target: "",

      playwrightInstructions: "",

      authentication: "",

      validationRules: "",

    },

  },


  governance: {

    lifecycle: "",

    reviewFrequency: "",

    retention: "",

  },

})

export function mapArtifactDefinitionCreationDraft(
  draft:ArtifactDefinitionCreationDraft,
){

  return {

    name:
      draft.identity.name,

    description:
      draft.identity.description || null,

    artifactType:
      draft.identity.artifactType
        .toLowerCase()
        .replace(/[^a-z0-9]+/g,"_")
        .replace(/^_|_$/g,""),

    requirementLevel:
      "Required",

    collectionMethod:
      draft.collection.mode === "automatic"
      ? "Automatic"
      : "Manual",

    collectionInstructions:
      draft.collection.mode === "automatic"
      ? draft.collection.automatic.playwrightInstructions || null
      : draft.collection.manual.instructions || null,

    expectedEvidenceMetadataJson:
      JSON.stringify({
        requiredMetadata:
          draft.collection.manual.requiredMetadata || "",
        reviewerGuidance:
          draft.collection.manual.reviewerGuidance || "",
      }),

    customFieldSchemaRegistryId:
      null,

    customFieldSchemaVersionNumber:
      null,

    artimationDefinitionId:
      null,

    artimationVersionId:
      null,

    effectiveFromUtc:
      null,

    effectiveToUtc:
      null,

    frameworkMappings:
      [],

    relationships:
      [],

  }

}

