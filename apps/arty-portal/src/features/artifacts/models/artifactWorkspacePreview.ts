import {
  artifactWorkspaceObjects,
} from "./artifactWorkspaceAdapter"

export const artifactWorkspacePreview =
  artifactWorkspaceObjects(
    [
      {
        id:"artifact-001",
        name:"Security Policy Artifact",
        status:"Active",
        owner:"Provider",
        evidenceCount:4,
        artifactType:"Policy",
        lifecycleState:"Published",
        description:"Governed security policy evidence definition.",
        applicability:"Assessment dependent",
        version:"1.0",
        frameworkMappings:[
          "CMMC",
          "NIST 800-171",
        ],
        uploadReady:true,
        reviewState:"Approved",
        lastUpdated:"2026-09-01",
      },
    ],
  )
