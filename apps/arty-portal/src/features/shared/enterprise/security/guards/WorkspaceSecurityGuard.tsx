interface WorkspaceSecurityGuardProps {

workspaceType:string | undefined

requiredScope:string

children:React.ReactNode

}



export default function WorkspaceSecurityGuard({

workspaceType,

requiredScope,

children,

}:WorkspaceSecurityGuardProps){


if(!workspaceType){

return null

}



if(

requiredScope!=="shared"

&&

workspaceType.toLowerCase()!==requiredScope.toLowerCase()

){

return null

}



return <>{children}</>

}
