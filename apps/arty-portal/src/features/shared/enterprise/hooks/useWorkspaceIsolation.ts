import {
useState,
} from "react"


export function useWorkspaceIsolation(

workspaceId:string | undefined

){

const [
previousWorkspace,
setPreviousWorkspace
]=useState(workspaceId)



return {

workspaceChanged:
previousWorkspace!==workspaceId,


clearWorkspaceState(){

setPreviousWorkspace(workspaceId)

},

}

}