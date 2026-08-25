import type {
ReactNode,
} from "react"

import {
DocumentWorkspaceContext,
} from "./DocumentWorkspaceContextModel"


export function DocumentWorkspaceProvider({

value,

children,

}:{

value:
import("./DocumentWorkspaceContextModel").DocumentWorkspaceContextValue

children:
ReactNode

}){

return (

<DocumentWorkspaceContext.Provider

value={value}

>

{children}

</DocumentWorkspaceContext.Provider>

)

}
