export type ArtifactContextScope =
  | "organization"
  | "provider";

export interface ArtifactContextBoundary {
  scope: ArtifactContextScope;
  organizationId: string;
  providerId?: string;
}

export interface OrganizationArtifactDisplayMetadata {
  artifactType: string;
  frameworkMappings: string[];
  collectionMethod?: string;
  usageCount: number;
  status: string;
  updatedAt: string;
}

export interface ProviderArtifactDisplayMetadata
  extends OrganizationArtifactDisplayMetadata {
  serviceAgreement?: string;
  deviceType?: string;
  providerAssignment?: string;
}

export function canDisplayProviderArtifactMetadata(
  context: ArtifactContextBoundary
): boolean {
  return context.scope === "provider";
}
