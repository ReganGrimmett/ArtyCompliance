import WorkspaceSecurityGuard from "../guards/WorkspaceSecurityGuard"



interface Props {

workspaceType:string | undefined

scope:string

children:React.ReactNode

}



export default function SecureWorkspaceRenderer({

workspaceType,

scope,

children,

}:Props){

return (

<WorkspaceSecurityGuard

workspaceType={workspaceType}

requiredScope={scope}

>

{children}

</WorkspaceSecurityGuard>

)

}
