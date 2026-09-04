export interface HistoricalArtifactPackageItem {

    artifactId:string

    artifactVersionId:string

    artifactName:string

    versionLabel:string

    hash?:string

    capturedAt:string

    readOnly:boolean

}


export interface HistoricalArtifactPackageView {

    packageId:string

    artifactId:string

    assessmentId:string

    state:
        | "Released"
        | "Archived"

    capturedAt:string

    artifacts:
        HistoricalArtifactPackageItem[]

    readOnly:boolean

}


export function createHistoricalArtifactPackageView(
input:HistoricalArtifactPackageView,
){

return {

...input,

readOnly:true,

artifacts:
input.artifacts.map(
artifact => ({
...artifact,
readOnly:true,
})
),

}

}

