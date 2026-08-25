import {
    enterpriseWorkspaceRegistry,
} from "../models/enterpriseWorkspaceRegistry"


export function useEnterpriseWorkspaceRegistry(){

    return {
        workspaces:
            enterpriseWorkspaceRegistry,

        findWorkspace(
            id:string,
        ){

            return enterpriseWorkspaceRegistry.find(
                workspace =>
                    workspace.id===id,
            )

        },

    }

}
