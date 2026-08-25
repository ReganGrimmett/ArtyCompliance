import {
useMemo,
useState,
} from "react"

import {
WorkspaceContextStore,
} from "./WorkspaceContextModel"

import type {
WorkspaceContext,
} from "../models/workspaceContextModel"


export function WorkspaceContextProvider(
props:{
children:React.ReactNode
}
){

const [
context,
setContext,
]=useState<WorkspaceContext | null>(null)


const value =
useMemo(
()=>({

context,

setContext,

clearContext:()=>setContext(null),

}),
[
context,
],
)


return (

<WorkspaceContextStore.Provider

value={value}

>

{props.children}

</WorkspaceContextStore.Provider>

)

}
