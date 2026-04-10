# EHD500 Mock Backend v1

Det här är en mycket enkel mock-backend för fas 2 i EHD500.

Den följer den låsta idén i projektmaterialet:
- backend är ett mellanlager
- första backendversionen ska vara en enkel mock
- samma payload ska kunna användas senare när riktig backend byggs
- ingen SNMP, ingen portmappning och ingen riktig switchkontakt finns här

## Endpoints

### GET /
Valfri enkel informationsruta för att se att tjänsten kör.

### POST /api/v1/port-status
Affärsendpointen i v1.

Request:
```json
{
  "switchId": "SW01",
  "portNumber": "3"
}
```

Success response:
```json
{
  "switchId": "SW01",
  "portNumber": "3",
  "status": "UP"
}
```

Error response:
```json
{
  "error": {
    "code": "PORT_NOT_FOUND",
    "message": "Port 3 finns inte på switch SW01."
  }
}
```

## Hårdkodad testdata

```json
{
  "SW01": {
    "1": "UP",
    "2": "DOWN",
    "3": "UP",
    "4": "UNKNOWN"
  },
  "SW02": {
    "1": "DOWN",
    "2": "UP"
  }
}
```

## Starta lokalt

### 1. Starta servern
```bash
python server.py
```

Servern startar på:
```text
http://127.0.0.1:8000
```

## Exempel med curl

### Lyckat svar
```bash
curl -X POST http://127.0.0.1:8000/api/v1/port-status \
  -H "Content-Type: application/json" \
  -d '{"switchId":"SW01","portNumber":"3"}'
```

### Port finns inte
```bash
curl -X POST http://127.0.0.1:8000/api/v1/port-status \
  -H "Content-Type: application/json" \
  -d '{"switchId":"SW01","portNumber":"9"}'
```

### Switch finns inte
```bash
curl -X POST http://127.0.0.1:8000/api/v1/port-status \
  -H "Content-Type: application/json" \
  -d '{"switchId":"SW99","portNumber":"1"}'
```

## Vad som fortfarande är mock

- ingen riktig switchkontakt
- ingen SNMP
- ingen RESTCONF
- ingen portmappning till ifIndex eller annan intern nyckel
- ingen databas
- inga realtidsdata
- ingen Unity-kod

## Nästa användning

Unity kan senare skicka samma två fält (`switchId`, `portNumber`) mot samma typ av endpoint.
Då behöver bara den interna datakällan bytas från hårdkodad data till riktig switchdata.
