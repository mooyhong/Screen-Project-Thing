import socket,time
with socket.socket(socket.AF_INET,socket.SOCK_DGRAM) as sock:
    for x,y in [(12,78),(46,44),(79,14)]:
        for repeat in range(3):
            for column in (x,x+1):
                sock.sendto(f'{column},{y}'.encode(),('127.0.0.1',47801))
            time.sleep(.17)
