# Device Code Flow

Device Code Flow lets input-constrained devices authenticate through a browser on another device.

## When to use

Use it for CLI tools, TV apps, mobile utilities, and IoT devices that cannot safely open an embedded browser.

## Request device code

```bash
curl -X POST http://localhost:5000/connect/device \
  -d client_id=device-client \
  -d scope="openid profile email resource_a_api"
```

The server returns `device_code`, `user_code`, `verification_uri`, `expires_in`, and `interval`.

## User verification

Open `http://localhost:5000/connect/verify`, enter the `user_code`, then approve or deny.

## Poll token endpoint

```bash
curl -X POST http://localhost:5000/connect/token \
  -d grant_type=urn:ietf:params:oauth:grant-type:device_code \
  -d client_id=device-client \
  -d device_code="DEVICE_CODE_FROM_RESPONSE"
```

The sample prepares the endpoint and verification UI. Full production polling should enforce interval, expiration, approval state, and abuse detection.

