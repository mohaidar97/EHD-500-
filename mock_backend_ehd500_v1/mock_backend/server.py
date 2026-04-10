from __future__ import annotations

import json
from http.server import BaseHTTPRequestHandler, HTTPServer
from typing import Any, Dict, Tuple

HOST = "0.0.0.0"
PORT = 8000

# Hårdkodad mockdata för fas 2.
MOCK_PORT_DATA: Dict[str, Dict[str, str]] = {
    "SW01": {
        "1": "UP",
        "2": "DOWN",
        "3": "UP",
        "4": "UNKNOWN",
    },
    "SW02": {
        "1": "DOWN",
        "2": "UP",
    },
}

ALLOWED_STATUSES = {"UP", "DOWN", "UNKNOWN"}


def build_error(code: str, message: str, status_code: int) -> Tuple[int, Dict[str, Any]]:
    return status_code, {"error": {"code": code, "message": message}}


def build_port_status_response(payload: Any) -> Tuple[int, Dict[str, Any]]:
    if not isinstance(payload, dict):
        return build_error("INVALID_REQUEST", "Request body måste vara giltig JSON.", 400)

    switch_id = payload.get("switchId")
    port_number = payload.get("portNumber")

    if not isinstance(switch_id, str) or not isinstance(port_number, str):
        return build_error(
            "INVALID_REQUEST",
            "switchId och portNumber måste vara strängar.",
            400,
        )

    switch_ports = MOCK_PORT_DATA.get(switch_id)
    if switch_ports is None:
        return build_error(
            "SWITCH_NOT_FOUND",
            f"Switch {switch_id} finns inte i mock-backenden.",
            404,
        )

    status = switch_ports.get(port_number)
    if status is None:
        return build_error(
            "PORT_NOT_FOUND",
            f"Port {port_number} finns inte på switch {switch_id}.",
            404,
        )

    if status not in ALLOWED_STATUSES:
        return build_error(
            "INTERNAL_ERROR",
            "Ogiltig mockstatus upptäcktes i backend-data.",
            500,
        )

    return 200, {
        "switchId": switch_id,
        "portNumber": port_number,
        "status": status,
    }


class MockBackendHandler(BaseHTTPRequestHandler):
    server_version = "EHD500MockBackend/1.0"

    def _send_json(self, status_code: int, payload: Dict[str, Any]) -> None:
        encoded = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(encoded)))
        self.end_headers()
        self.wfile.write(encoded)

    def do_GET(self) -> None:
        if self.path != "/":
            self._send_json(404, {"error": {"code": "NOT_FOUND", "message": "Endpoint finns inte."}})
            return

        self._send_json(
            200,
            {
                "service": "EHD500 Mock Backend v1",
                "endpoint": "/api/v1/port-status",
                "method": "POST",
            },
        )

    def do_POST(self) -> None:
        if self.path != "/api/v1/port-status":
            response_body = {"error": {"code": "NOT_FOUND", "message": "Endpoint finns inte."}}
            print("POST received on wrong path:", self.path)
            print("Response status:", 404)
            print("Response body:", response_body)
            self._send_json(404, response_body)
            return

        content_length = int(self.headers.get("Content-Length", "0"))
        raw_body = self.rfile.read(content_length)

        print("POST received on path:", self.path)
        print("Raw body:", raw_body.decode("utf-8", errors="replace"))

        try:
            payload = json.loads(raw_body.decode("utf-8")) if raw_body else None
        except json.JSONDecodeError:
            status_code, response_body = build_error(
                "INVALID_REQUEST",
                "Request body måste vara giltig JSON.",
                400,
            )
            print("Response status:", status_code)
            print("Response body:", response_body)
            self._send_json(status_code, response_body)
            return

        status_code, response_body = build_port_status_response(payload)
        print("Response status:", status_code)
        print("Response body:", response_body)
        self._send_json(status_code, response_body)

    def log_message(self, format: str, *args: Any) -> None:
        # Tystare console output för mock-fasen.
        return


def run_server(host: str = HOST, port: int = PORT) -> None:
    httpd = HTTPServer((host, port), MockBackendHandler)
    print(f"EHD500 Mock Backend v1 kör på http://{host}:{port}")
    httpd.serve_forever()


if __name__ == "__main__":
    run_server()
