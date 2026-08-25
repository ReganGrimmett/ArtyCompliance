import {
useMemo,
} from "react"

import {
filterWorkspaceObjects,
selectedWorkspaceObject,
} from "../models/workspaceQueryModel"

import type {
WorkspaceObject,
} from "../models/domainWorkspaceAdapters"


import {
useWorkspaceInteraction,
} from "./useWorkspaceInteraction"


export function useWorkspaceQuery(
objects:WorkspaceObject[],
){

const {
state,
actions,
}=useWorkspaceInteraction()


const filteredObjects=useMemo(
()=>filterWorkspaceObjects(
objects,
state.search,
),
[
objects,
state.search,
],
)


const selectedObject=useMemo(
()=>selectedWorkspaceObject(
filteredObjects,
state.selectedObjectId,
),
[
filteredObjects,
state.selectedObjectId,
],
)


return {
state,
actions,
objects:filteredObjects,
selectedObject,
}

}
