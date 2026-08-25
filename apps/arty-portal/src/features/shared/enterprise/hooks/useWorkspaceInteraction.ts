import {
  useMemo,
  useState,
} from "react"

import type {
  WorkspaceInteractionState,
} from "../models/workspaceInteractionModel"

import {
  defaultWorkspaceInteractionState,
} from "../models/workspaceInteractionModel"


export function useWorkspaceInteraction(){

const [
state,
setState,
]=useState<WorkspaceInteractionState>(
defaultWorkspaceInteractionState,
)

const actions=useMemo(
()=>({

setSearch(
value:string,
){

setState(
current=>({
...current,
search:value,
}),
)

},

selectObject(
id:string,
){

setState(
current=>({
...current,
selectedObjectId:id,
}),
)

},

}),
[],
)


return {
state,
actions,
}

}