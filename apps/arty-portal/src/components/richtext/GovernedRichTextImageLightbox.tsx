import {
  Alert,
  Box,
  Button,
  CircularProgress,
  Dialog,
  DialogContent,
  DialogTitle,
  IconButton,
  Slider,
  Stack,
  Tooltip,
  Typography,
} from '@mui/material'

import CloseRoundedIcon
  from '@mui/icons-material/CloseRounded'

import ZoomInRoundedIcon
  from '@mui/icons-material/ZoomInRounded'

import ZoomOutRoundedIcon
  from '@mui/icons-material/ZoomOutRounded'

import FitScreenRoundedIcon
  from '@mui/icons-material/FitScreenRounded'

import {
  useEffect,
  useRef,
  useState,
} from 'react'

import type {
  PointerEvent as ReactPointerEvent,
} from 'react'

import {
  loadOrganizationArtifactRichTextImageBlob,
} from '../../features/artifacts/services/organizationArtifactRichTextImageView'

import type {
  GovernedRichTextImageAssetContext,
} from './GovernedRichTextImageExtension'

type Props = {
  open: boolean
  imageAssets:
    GovernedRichTextImageAssetContext
  assetId:
    string |
    null
  alt?: string
  onClose: () => void
}

type NaturalSize = {
  width: number
  height: number
}

type PanState = {
  pointerId: number
  clientX: number
  clientY: number
  scrollLeft: number
  scrollTop: number
}

const minimumZoom =
  10

const maximumZoom =
  400

function clampZoom(
  value: number,
) {
  return Math.max(
    minimumZoom,
    Math.min(
      maximumZoom,
      Math.round(
        value,
      ),
    ),
  )
}

export default function GovernedRichTextImageLightbox(
  props: Props,
) {
  const [
    objectUrl,
    setObjectUrl,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  const [
    error,
    setError,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  const [
    loading,
    setLoading,
  ] =
    useState(
      false,
    )

  const [
    zoomPct,
    setZoomPct,
  ] =
    useState(
      100,
    )

  const [
    naturalSize,
    setNaturalSize,
  ] =
    useState<
      NaturalSize |
      null
    >(
      null,
    )

  const viewportRef =
    useRef<
      HTMLDivElement |
      null
    >(
      null,
    )

  const panRef =
    useRef<
      PanState |
      null
    >(
      null,
    )

  useEffect(
    () => {
      if (
        !props.open ||
        !props.assetId
      ) {
        return
      }

      const controller =
        new AbortController()

      let localObjectUrl:
        string |
        null =
          null

      /*
       * Defer UI reset to the browser task queue so this effect
       * starts external synchronization without synchronously
       * cascading React state updates.
       */
      const resetTimer =
        globalThis.setTimeout(
          () => {
            if (
              controller
                .signal
                .aborted
            ) {
              return
            }

            setObjectUrl(
              null,
            )

            setError(
              null,
            )

            setNaturalSize(
              null,
            )

            setZoomPct(
              100,
            )

            setLoading(
              true,
            )
          },
          0,
        )

      void loadOrganizationArtifactRichTextImageBlob(
        props.imageAssets
          .organizationId,
        props.imageAssets
          .artifactId,
        props.assetId,
        controller.signal,
      )
        .then(
          blob => {
            if (
              controller
                .signal
                .aborted
            ) {
              return
            }

            localObjectUrl =
              URL.createObjectURL(
                blob,
              )

            setObjectUrl(
              localObjectUrl,
            )
          },
        )
        .catch(
          caught => {
            if (
              controller
                .signal
                .aborted
            ) {
              return
            }

            setError(
              caught instanceof
                Error
                ? caught.message
                : 'Unable to load the governed image.',
            )
          },
        )
        .finally(
          () => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setLoading(
                false,
              )
            }
          },
        )

      return () => {
        globalThis.clearTimeout(
          resetTimer,
        )

        controller.abort()

        if (
          localObjectUrl
        ) {
          URL.revokeObjectURL(
            localObjectUrl,
          )
        }
      }
    },
    [
      props.open,
      props.assetId,
      props.imageAssets
        .organizationId,
      props.imageAssets
        .artifactId,
    ],
  )
  function fitToWindow(
    size:
      NaturalSize =
        naturalSize ??
        {
          width:
            0,
          height:
            0,
        },
  ) {
    const viewport =
      viewportRef.current

    if (
      !viewport ||
      size.width <=
        0 ||
      size.height <=
        0
    ) {
      return
    }

    const availableWidth =
      Math.max(
        1,
        viewport.clientWidth -
        48,
      )

    const availableHeight =
      Math.max(
        1,
        viewport.clientHeight -
        48,
      )

    const widthScale =
      availableWidth /
      size.width

    const heightScale =
      availableHeight /
      size.height

    const fit =
      Math.min(
        widthScale,
        heightScale,
        1,
      ) *
      100

    setZoomPct(
      clampZoom(
        fit,
      ),
    )

    viewport.scrollTo({
      left:
        0,
      top:
        0,
      behavior:
        'auto',
    })
  }

  function showActualPixels() {
    setZoomPct(
      100,
    )
  }

  function zoomBy(
    delta: number,
  ) {
    setZoomPct(
      current =>
        clampZoom(
          current +
          delta,
        ),
    )
  }

  function beginPan(
    event:
      ReactPointerEvent<
        HTMLDivElement
      >,
  ) {
    const viewport =
      viewportRef.current

    if (
      !viewport ||
      event.button !==
        0
    ) {
      return
    }

    panRef.current = {
      pointerId:
        event.pointerId,
      clientX:
        event.clientX,
      clientY:
        event.clientY,
      scrollLeft:
        viewport.scrollLeft,
      scrollTop:
        viewport.scrollTop,
    }

    viewport.setPointerCapture(
      event.pointerId,
    )

    event.preventDefault()
  }

  function continuePan(
    event:
      ReactPointerEvent<
        HTMLDivElement
      >,
  ) {
    const viewport =
      viewportRef.current

    const pan =
      panRef.current

    if (
      !viewport ||
      !pan ||
      pan.pointerId !==
        event.pointerId
    ) {
      return
    }

    viewport.scrollLeft =
      pan.scrollLeft -
      (
        event.clientX -
        pan.clientX
      )

    viewport.scrollTop =
      pan.scrollTop -
      (
        event.clientY -
        pan.clientY
      )
  }

  function endPan(
    event:
      ReactPointerEvent<
        HTMLDivElement
      >,
  ) {
    const viewport =
      viewportRef.current

    const pan =
      panRef.current

    if (
      !viewport ||
      !pan ||
      pan.pointerId !==
        event.pointerId
    ) {
      return
    }

    if (
      viewport.hasPointerCapture(
        event.pointerId,
      )
    ) {
      viewport.releasePointerCapture(
        event.pointerId,
      )
    }

    panRef.current =
      null
  }

  const displayWidth =
    naturalSize
      ? Math.max(
          1,
          naturalSize.width *
          (
            zoomPct /
            100
          ),
        )
      : undefined

  return (
    <Dialog
      open={
        props.open
      }
      onClose={
        props.onClose
      }
      fullScreen
    >
      <DialogTitle
        sx={{
          display:
            'flex',
          alignItems:
            'center',
          justifyContent:
            'space-between',
          gap:
            2,
          borderBottom:
            1,
          borderColor:
            'divider',
          py:
            1.25,
        }}
      >
        <Box
          sx={{
            minWidth:
              0,
          }}
        >
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                800,
            }}
          >
            Full Resolution Image
          </Typography>

          <Typography
            variant="caption"
            color="text.secondary"
            sx={{
              display:
                'block',
              overflow:
                'hidden',
              textOverflow:
                'ellipsis',
              whiteSpace:
                'nowrap',
              maxWidth: {
                xs:
                  240,
                sm:
                  560,
                lg:
                  900,
              },
            }}
          >
            {
              props.alt?.trim() ||
              'Governed Artifact image'
            }
          </Typography>
        </Box>

        <Tooltip title="Close image viewer">
          <IconButton
            aria-label="Close full resolution image viewer"
            onClick={
              props.onClose
            }
          >
            <CloseRoundedIcon />
          </IconButton>
        </Tooltip>
      </DialogTitle>

      <Box
        sx={{
          px:
            1.5,
          py:
            1,
          borderBottom:
            1,
          borderColor:
            'divider',
          bgcolor:
            'background.paper',
        }}
      >
        <Stack
          direction={{
            xs:
              'column',
            md:
              'row',
          }}
          spacing={1.25}
          sx={{
            alignItems: {
              xs:
                'stretch',
              md:
                'center',
            },
          }}
        >
          <Stack
            direction="row"
            spacing={0.75}
            sx={{
              alignItems:
                'center',
              flexWrap:
                'wrap',
            }}
          >
            <Button
              size="small"
              variant="outlined"
              startIcon={
                <FitScreenRoundedIcon />
              }
              disabled={
                !naturalSize
              }
              onClick={() =>
                fitToWindow()
              }
            >
              Fit
            </Button>

            <Button
              size="small"
              variant="outlined"
              disabled={
                !naturalSize
              }
              onClick={
                showActualPixels
              }
            >
              100%
            </Button>

            <Tooltip title="Zoom out">
              <span>
                <IconButton
                  size="small"
                  disabled={
                    !naturalSize ||
                    zoomPct <=
                      minimumZoom
                  }
                  onClick={() =>
                    zoomBy(
                      -10,
                    )
                  }
                >
                  <ZoomOutRoundedIcon />
                </IconButton>
              </span>
            </Tooltip>

            <Tooltip title="Zoom in">
              <span>
                <IconButton
                  size="small"
                  disabled={
                    !naturalSize ||
                    zoomPct >=
                      maximumZoom
                  }
                  onClick={() =>
                    zoomBy(
                      10,
                    )
                  }
                >
                  <ZoomInRoundedIcon />
                </IconButton>
              </span>
            </Tooltip>

            <Typography
              variant="body2"
              sx={{
                minWidth:
                  58,
                fontWeight:
                  750,
              }}
            >
              {
                `${zoomPct}%`
              }
            </Typography>
          </Stack>

          <Slider
            min={
              minimumZoom
            }
            max={
              maximumZoom
            }
            step={
              5
            }
            value={
              zoomPct
            }
            disabled={
              !naturalSize
            }
            onChange={(
              _event,
              value,
            ) => {
              if (
                typeof value ===
                  'number'
              ) {
                setZoomPct(
                  clampZoom(
                    value,
                  ),
                )
              }
            }}
            valueLabelDisplay="auto"
            sx={{
              width: {
                xs:
                  '100%',
                md:
                  320,
              },
            }}
          />

          <Typography
            variant="caption"
            color="text.secondary"
            sx={{
              ml: {
                md:
                  'auto',
              },
            }}
          >
            Drag the image to pan. 100% displays the original pixel dimensions.
          </Typography>
        </Stack>
      </Box>

      <DialogContent
        sx={{
          p:
            0,
          overflow:
            'hidden',
          bgcolor:
            'background.default',
        }}
      >
        {error && (
          <Alert
            severity="error"
            sx={{
              m:
                2,
            }}
          >
            {error}
          </Alert>
        )}

        {loading && (
          <Stack
            spacing={1.5}
            sx={{
              height:
                '100%',
              alignItems:
                'center',
              justifyContent:
                'center',
            }}
          >
            <CircularProgress />

            <Typography
              variant="body2"
              color="text.secondary"
            >
              Loading governed full resolution image...
            </Typography>
          </Stack>
        )}

        {!loading &&
          !error &&
          objectUrl && (
            <Box
              ref={
                viewportRef
              }
              onPointerDown={
                beginPan
              }
              onPointerMove={
                continuePan
              }
              onPointerUp={
                endPan
              }
              onPointerCancel={
                endPan
              }
              sx={{
                width:
                  '100%',
                height:
                  '100%',
                overflow:
                  'auto',
                overscrollBehavior:
                  'contain',
                touchAction:
                  'none',
                cursor:
                  'grab',
                userSelect:
                  'none',
              }}
            >
              <Box
                sx={{
                  minWidth:
                    '100%',
                  minHeight:
                    '100%',
                  display:
                    'flex',
                  alignItems:
                    'center',
                  justifyContent:
                    'center',
                  p:
                    3,
                }}
              >
                <Box
                  component="img"
                  src={
                    objectUrl
                  }
                  alt={
                    props.alt ??
                    ''
                  }
                  draggable={
                    false
                  }
                  onLoad={
                    event => {
                      const image =
                        event.currentTarget

                      const size = {
                        width:
                          image.naturalWidth,
                        height:
                          image.naturalHeight,
                      }

                      setNaturalSize(
                        size,
                      )

                      requestAnimationFrame(
                        () =>
                          fitToWindow(
                            size,
                          ),
                      )
                    }
                  }
                  sx={{
                    width:
                      displayWidth ??
                      'auto',
                    maxWidth:
                      'none',
                    height:
                      'auto',
                    flex:
                      '0 0 auto',
                    pointerEvents:
                      'none',
                  }}
                />
              </Box>
            </Box>
          )}
      </DialogContent>
    </Dialog>
  )
}
