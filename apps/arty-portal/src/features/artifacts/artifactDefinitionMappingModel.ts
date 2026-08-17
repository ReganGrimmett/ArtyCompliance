export const artifactDefinitionDirectMappingScope =
  'Node' as const

export function isDirectArtifactDefinitionMappingScope(
  mappingScope: string,
) {
  return (
    mappingScope ===
    artifactDefinitionDirectMappingScope
  )
}

export function isAssessableArtifactDefinitionNodeType(
  nodeType: string,
) {
  return (
    nodeType === 'Control' ||
    nodeType === 'Requirement'
  )
}
