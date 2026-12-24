def second(f,n,timeout=120):
    e=time.time()+timeout
    while time.time()<e:
        if sum('Music:' in l for _,l in f.logs)>=n: return True
        f.pg.wait_for_timeout(60)
    return False
