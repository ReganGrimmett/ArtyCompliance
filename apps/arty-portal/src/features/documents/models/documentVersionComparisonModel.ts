export interface DocumentVersion {

version:string

author:string

content:string

}


export interface DocumentVersionComparison {

changed:boolean

}


export function compareVersions(
oldVersion:DocumentVersion,
newVersion:DocumentVersion
):DocumentVersionComparison{

return {
changed:
oldVersion.content !== newVersion.content
}

}
