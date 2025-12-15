# XRAI AWS Building Blocks

AWS cloud AI providers for Meta XR AI Building Blocks. This package enables Unity developers to use AWS AI services (Bedrock, Polly, Rekognition, Transcribe) as drop-in providers for Meta's AI Building Blocks framework.

## Overview

This package implements Meta's AI Building Blocks interfaces using AWS services, allowing you to:

- Use Claude models via AWS Bedrock for multimodal chat (text and image)
- Generate speech from text using AWS Polly
- Detect objects in images using AWS Rekognition
- Transcribe speech to text using AWS Transcribe streaming

## Requirements

- Unity 2021.3 or later (developed with Unity 6000.2)
- Meta XR SDK with AI Building Blocks
- AWS account with appropriate service permissions

## Installation

1. Open the Unity Package Manager (Window > Package Manager)
2. Click the "+" button in the top-left corner
3. Select "Add package from git URL..."
4. Enter the following URL:

```
https://github.com/rikturnbull/xr-ai-aws-building-blocks.git?path=Packages/uk.co.controlz.aibb.aws
```

## Included Providers

### AWSBedrockAnthropicProvider

Implements `IChatTask` for multimodal chat using Claude models via AWS Bedrock.

**Features:**
- Text and image input support
- Configurable Claude model selection
- Vision/multimodal capabilities

**Create Asset:** Right-click > Create > Meta > AI > Provider Assets > Cloud > Bedrock Anthropic

**Configuration:**
- Access Key: Your AWS access key
- Secret Key: Your AWS secret key
- Region: AWS region (e.g., eu-west-1, us-east-1)
- Model: Bedrock model ID (e.g., anthropic.claude-3-haiku-20240307-v1:0)
- Default Prompt: Fallback prompt when none provided

### AWSPollyProvider

Implements `ITextToSpeechTask` for speech synthesis using AWS Polly.

**Features:**
- Multiple voice options (US/UK English and more)
- Neural, standard, and generative engines
- PCM audio output at 16kHz

**Create Asset:** Right-click > Create > Meta > AI > Provider Assets > Cloud > AWS Polly

**Configuration:**
- Access Key: Your AWS access key
- Secret Key: Your AWS secret key
- Region: AWS region
- Voice ID: Polly voice (e.g., Joanna, Matthew, Amy, Brian)
- Engine: standard, neural, generative, or long-form

### AWSRekognitionProvider

Implements `IObjectDetectionTask` for object detection using AWS Rekognition.

**Features:**
- Label detection with bounding boxes
- Configurable confidence threshold
- Returns standard JSON format compatible with AI Building Blocks

**Create Asset:** Right-click > Create > Meta > AI > Provider Assets > Cloud > AWS Rekognition

**Configuration:**
- Access Key: Your AWS access key
- Secret Key: Your AWS secret key
- Region: AWS region
- Min Confidence: Minimum detection confidence (0-100)
- Max Labels: Maximum number of labels to return

### AWSTranscribeProvider

Implements `ISpeechToTextTask` for real-time speech transcription using AWS Transcribe streaming.

**Features:**
- Real-time streaming transcription
- Multiple language support
- Automatic WAV header stripping

**Create Asset:** Right-click > Create > Meta > AI > Provider Assets > Cloud > AWS Transcribe

**Configuration:**
- Access Key: Your AWS access key
- Secret Key: Your AWS secret key
- Region: AWS region
- Language Code: Transcription language (e.g., en-US, en-GB, es-ES)

## Usage

### Basic Setup

1. Create a provider asset for the AWS service you want to use
2. Configure the AWS credentials and service-specific settings
3. Assign the provider to a Meta AI Building Blocks component (e.g., LLMAgent, SpeechToTextAgent)

## AWS Permissions

Ensure your AWS IAM user or role has the following permissions:

- **Bedrock:** `bedrock:InvokeModel`
- **Polly:** `polly:SynthesizeSpeech`
- **Rekognition:** `rekognition:DetectLabels`
- **Transcribe:** `transcribe:StartStreamTranscription`

## Security Considerations

- Do not commit AWS credentials to source control
- Use IAM roles with minimum required permissions

## License

See LICENSE file for details.
