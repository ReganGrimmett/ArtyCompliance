import {
useMemo,
useState,
} from "react"

import {
defaultWorkspacePreferences,
} from "../models/workspacePreferenceModel"

import type {
WorkspacePreferences,
WorkspaceSavedView,
} from "../models/workspacePreferenceModel"


export function useWorkspacePreferences(){

const [
preferences,
setPreferences,
]=useState<WorkspacePreferences>(
defaultWorkspacePreferences,
)


const actions=useMemo(
()=>({

setViewMode(
viewMode:WorkspacePreferences["viewMode"],
){

setPreferences(
current=>({
...current,
viewMode,
}),
)

},


setColumns(
columns:string[],
){

setPreferences(
current=>({
...current,
visibleColumns:columns,
}),
)

},


saveView(
view:WorkspaceSavedView,
){

setPreferences(
current=>({
...current,
savedViews:[
...current.savedViews,
view,
],
}),
)

},


}),

[],
)


return {

preferences,

actions,

}

}
