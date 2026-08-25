import {
    workspaceNavigationItems,
} from "../../shared/enterprise/models/workspaceNavigationAdapter"


export interface DashboardWorkspaceCard {

    workspaceId:string

    title:string

    description:string

    route:string

}


export const dashboardWorkspaceCards:
DashboardWorkspaceCard[] =
workspaceNavigationItems.map(
    item => ({

        workspaceId:
            item.id,

        title:
            item.label,

        description:
            item.description,

        route:
            item.route,

    }),
)
