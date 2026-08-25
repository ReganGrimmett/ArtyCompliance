export type WorkspaceObject = {
  id:string
  name:string
  status:string
  metadata?:Record<string,string>
}

export function createWorkspaceObject(
id:string,
name:string,
status:string,
metadata?:Record<string,string>,
):WorkspaceObject {

return {
id,
name,
status,
metadata,
}

}
