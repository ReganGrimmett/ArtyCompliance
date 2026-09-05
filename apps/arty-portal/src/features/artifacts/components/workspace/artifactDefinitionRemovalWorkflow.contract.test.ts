import {
 describe,
 expect,
 it,
} from "vitest"

import apiSource from "../../../../services/api/artifactDefinitions.ts?raw"
import commandsSource from "../../models/artifactWorkspaceCommands.ts?raw"

import workspaceSource from "./ArtifactWorkspaceExperience.tsx?raw"
import actionsSource from "./ArtifactInventoryActions.tsx?raw"
import dialogSource from "./ArtifactDefinitionRemovalDialog.tsx?raw"


describe(
 "Artifact Definition governed removal workflow",
 () => {

  it(
   "exposes canonical removal planning and physical delete API boundaries",
   () => {

    expect(
     apiSource,
    )
    .toContain(
     "getArtifactDefinitionRemovalPlan",
    )

    expect(
     apiSource,
    )
    .toContain(
     "/removal-plan",
    )

    expect(
     apiSource,
    )
    .toContain(
     "deleteArtifactDefinition",
    )

    expect(
     apiSource,
    )
    .toContain(
     "apiClient.delete",
    )

    expect(
     apiSource,
    )
    .toContain(
     "expectedConcurrencyToken",
    )

   },
  )


  it(
   "does not implement workspace Delete by silently retiring the definition",
   () => {

    expect(
     commandsSource,
    )
    .toContain(
     "return deleteArtifactDefinition(",
    )

    const deleteBoundary =
     commandsSource.match(
      /export async function deleteArtifactWorkspaceDefinition[\s\S]*$/,
     )?.[0] ?? ""

    expect(
     deleteBoundary,
    )
    .not
    .toContain(
     "return retireArtifactDefinition(",
    )

   },
  )


  it(
   "resolves Delete versus Retire before applying the inventory action",
   () => {

    expect(
     workspaceSource,
    )
    .toContain(
     "getArtifactDefinitionRemovalPlan",
    )

    expect(
     workspaceSource,
    )
    .toContain(
     'removalPlan.action ===',
    )

    expect(
     workspaceSource,
    )
    .toContain(
     '"Delete"',
    )

    expect(
     workspaceSource,
    )
    .toContain(
     "deleteArtifactWorkspaceDefinition",
    )

    expect(
     workspaceSource,
    )
    .toContain(
     "retireArtifactWorkspaceDefinition",
    )

    expect(
     workspaceSource,
    )
    .toContain(
     "ArtifactDefinitionRemovalDialog",
    )

   },
  )


  it(
   "presents deletion as Remove until the governed lifecycle decision is known",
   () => {

    expect(
     actionsSource,
    )
    .toContain(
     "Remove",
    )

    expect(
     dialogSource,
    )
    .toContain(
     "Delete Artifact Definition",
    )

    expect(
     dialogSource,
    )
    .toContain(
     "Retire Artifact Definition",
    )

    expect(
     dialogSource,
    )
    .toContain(
     "audit trail is retained",
    )

    expect(
     dialogSource,
    )
    .toContain(
     "immutable historical truth",
    )

   },
  )

 },
)