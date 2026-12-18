
import socket
import json

server = socket.socket(
    socket.AF_INET,
    socket.SOCK_DGRAM
)

server.bind(("127.0.0.1", 5005))

print("En attente des messages Python...")

while True:

    message, address = server.recvfrom(1024)

    data = json.loads(
        message.decode("utf-8")
    )

    print(
        f"Main : {data['hand']} | "
        f"Geste : {data['gesture']} | "
        f"Score : {data['confidence']:.2f} | "
        f"Suivie : {data['isTracked']}"
    )
