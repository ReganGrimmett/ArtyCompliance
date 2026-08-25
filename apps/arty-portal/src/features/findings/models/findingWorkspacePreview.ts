import {
findingWorkspaceObjects,
} from "./findingWorkspaceAdapter"

export const findingWorkspacePreview =
findingWorkspaceObjects(
[
{
id:"finding-001",
title:"Missing MFA Configuration",
severity:"High",
status:"Open",
},
],
)
