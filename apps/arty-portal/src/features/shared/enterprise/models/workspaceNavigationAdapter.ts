import {
    enterpriseWorkspaceRegistry,
} from "./enterpriseWorkspaceRegistry"


export interface WorkspaceNavigationItem {

    id:string

    label:string

    description:string

    route:string

}


export const workspaceNavigationItems:
WorkspaceNavigationItem[] =
enterpriseWorkspaceRegistry.map(
    workspace => ({

        id:
            workspace.id,

        label:
            workspace.title,

        description:
            workspace.description,

        route:
            `/workspace/${workspace.id}`,

    }),
)


export function resolveWorkspaceRoute(
    workspaceId:string,
){

    const workspace =
        workspaceNavigationItems.find(
            item =>
                item.id===workspaceId,
        )


    return workspace?.route ?? null

}
