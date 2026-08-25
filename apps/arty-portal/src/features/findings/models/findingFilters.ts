export type FindingWorkspaceFilters = {

    search?: string

    severity?: string

    status?: string

    assignedTo?: string

    overdueOnly?: boolean

}



export function createDefaultFindingFilters():

FindingWorkspaceFilters {

return {

    search:"",
    severity:"",
    status:"",
    assignedTo:"",
    overdueOnly:false,

}

}
