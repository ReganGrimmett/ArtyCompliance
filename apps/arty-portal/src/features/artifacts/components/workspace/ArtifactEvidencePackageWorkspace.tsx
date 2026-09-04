import {
Card,
CardContent,
Typography,
Stack,
} from "@mui/material"

import {
ArtifactHistoricalPackageViewer,
} from "./ArtifactHistoricalPackageViewer"

import {
createHistoricalArtifactPackageView,
type HistoricalArtifactPackageView,
} from "../../models/artifactHistoricalPackageViewerModel"

import {
type ArtifactEvidencePackage,
} from "../../models/artifactEvidencePackageModel"


type Props = {

package:
ArtifactEvidencePackage

historicalPackage?:
HistoricalArtifactPackageView

}


export default function ArtifactEvidencePackageWorkspace(
props:Props,
){

const historicalPackage =
props.historicalPackage
?
createHistoricalArtifactPackageView(
props.historicalPackage
)
:
null


return (

<Stack spacing={2}>

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Evidence Package
</Typography>

<Typography color="text.secondary">
Required evidence, collection, validation, and assessment usage.
</Typography>

</CardContent>

</Card>


{
historicalPackage && (

<ArtifactHistoricalPackageViewer

packageView={
historicalPackage
}

/>

)
}

</Stack>

)

}

