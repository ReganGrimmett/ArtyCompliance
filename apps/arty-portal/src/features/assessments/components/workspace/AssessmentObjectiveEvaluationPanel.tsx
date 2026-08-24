import {
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from "@mui/material"


const objectives = [
  {
    id: "[a]",
    title: "Authorized users identified",
    status: "Trending Met",
  },
  {
    id: "[b]",
    title: "System access controls enforced",
    status: "Needs Evidence",
  },
  {
    id: "[c]",
    title: "Access permissions reviewed",
    status: "Trending Met",
  },
]


export default function AssessmentObjectiveEvaluationPanel() {

  return (
    <Card
      variant="outlined"
    >

      <CardContent>

        <Stack spacing={2}>

          <Typography
            variant="subtitle1"
            sx={{
              fontWeight: 700,
            }}
          >
            Objective Evaluation
          </Typography>


          {
            objectives.map(objective => (
              <Stack
                key={objective.id}
                direction="row"
                sx={{
                  justifyContent: "space-between",
                  alignItems: "center",
                }}
              >

                <Typography
                  variant="body2"
                >
                  {objective.id} {objective.title}
                </Typography>


                <Chip
                  size="small"
                  label={objective.status}
                />

              </Stack>
            ))
          }


        </Stack>

      </CardContent>

    </Card>
  )
}
