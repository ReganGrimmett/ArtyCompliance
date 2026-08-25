import DocumentsWorkspaceExperience from "../../documents/components/workspace/DocumentWorkspaceExperience"
import ArtifactWorkspaceExperience from "../../artifacts/components/workspace/ArtifactWorkspaceExperience"
import EvidenceWorkspaceExperience from "../../evidence/components/workspace/EvidenceWorkspaceExperience"
import SSPWorkspaceExperience from "../../ssp/components/workspace/SSPWorkspaceExperience"
import FindingOperationalWorkspace from "../../findings/components/workspace/FindingOperationalWorkspace"
import POAMOperationalWorkspace from "../../poam/components/workspace/POAMOperationalWorkspace"
import FrameworkOperationalWorkspace from "../../frameworks/components/workspace/FrameworkOperationalWorkspace"

export const complianceWorkspaceRegistry = {
documents: DocumentsWorkspaceExperience,
artifacts: ArtifactWorkspaceExperience,
evidence: EvidenceWorkspaceExperience,
ssp: SSPWorkspaceExperience,
findings: FindingOperationalWorkspace,
poam: POAMOperationalWorkspace,
frameworks: FrameworkOperationalWorkspace
}
