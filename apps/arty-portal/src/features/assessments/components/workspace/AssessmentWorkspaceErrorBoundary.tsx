import {
  Component,
  type ErrorInfo,
  type ReactNode,
} from "react"

import {
  Alert,
  Button,
  Stack,
  Typography,
} from "@mui/material"


interface Props {
  children: ReactNode
}


interface State {
  hasError: boolean
}


export default class AssessmentWorkspaceErrorBoundary extends Component<Props, State> {

  state: State = {
    hasError: false,
  }


  static getDerivedStateFromError(): State {
    return {
      hasError: true,
    }
  }


  componentDidCatch(
    error: Error,
    info: ErrorInfo,
  ) {
    console.error(
      "Assessment Workspace rendering failure",
      error,
      info,
    )
  }


  retry = () => {
    this.setState({
      hasError: false,
    })
  }


  render() {

    if (this.state.hasError) {
      return (
        <Stack
          spacing={2}
          sx={{
            p: 3,
          }}
        >

          <Typography
            variant="h6"
          >
            Assessment Workspace Unavailable
          </Typography>


          <Alert severity="error">
            The assessment workspace could not be displayed.
            Please try again.
          </Alert>


          <Button
            variant="contained"
            onClick={this.retry}
          >
            Retry
          </Button>

        </Stack>
      )
    }


    return this.props.children
  }
}
