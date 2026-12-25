"""Use immediately after Reset. First three star locations on the LED floor."""
import socket,time
with socket.socket(socket.AF_INET,socket.SOCK_DGRAM) as sock:
    for x,y in [(11,23),(33,14),(59,22)]:
        for repeat in range(3):
            for column in (x,x+1):
                sock.sendto(f'{column},{y}'.encode(),('127.0.0.1',47801))
            time.sleep(.17)
