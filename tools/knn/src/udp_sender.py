
import socket
import json


class UDPSender:

    def __init__(self, ip="127.0.0.1", port=5005):

        self.address = (ip, port)

        self.socket = socket.socket(
            socket.AF_INET,
            socket.SOCK_DGRAM
        )

        print(f"UDP Sender initialisé : {ip}:{port}")

    def send_gesture(
        self,
        hand,
        gesture,
        confidence,
        raw_gesture="None",
        is_tracked=True
    ):

        data = {
            "hand": hand,
            "gesture": str(gesture),
            "rawGesture": str(raw_gesture),
            "confidence": float(confidence),
            "isTracked": bool(is_tracked)
        }

        message = json.dumps(data)

        self.socket.sendto(
            message.encode("utf-8"),
            self.address
        )

    def close(self):

        self.socket.close()

        print("UDP Sender fermé.")
