from server import build_port_status_response


status_code, body = build_port_status_response({"switchId": "SW01", "portNumber": "3"})
assert status_code == 200
assert body == {"switchId": "SW01", "portNumber": "3", "status": "UP"}

status_code, body = build_port_status_response({"switchId": "SW01", "portNumber": "9"})
assert status_code == 404
assert body["error"]["code"] == "PORT_NOT_FOUND"

status_code, body = build_port_status_response({"switchId": "SW99", "portNumber": "1"})
assert status_code == 404
assert body["error"]["code"] == "SWITCH_NOT_FOUND"

status_code, body = build_port_status_response({"switchId": "SW01", "portNumber": 3})
assert status_code == 400
assert body["error"]["code"] == "INVALID_REQUEST"

print("All mock-backend logic tests passed.")
