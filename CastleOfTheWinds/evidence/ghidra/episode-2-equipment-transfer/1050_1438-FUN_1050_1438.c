// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:1438; signature and types are provisional.
// Calls: [FUN_1050_14f4, KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK, FUN_1068_0000, FUN_1068_070a]
// Callers: [FUN_10c8_0ed2]

void __stdcall16far FUN_1050_1438(undefined2 param_1,undefined2 param_2)

{
  byte bVar1;
  int iVar2;
  int iVar3;
  uint *puVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  
  uVar5 = 0x32f0;
  uVar6 = param_2;
  iVar2 = LOCALLOCK();
  if (((*(byte *)(iVar2 + 8) & 2) != 0) && (iVar3 = FUN_1050_14f4(param_1,param_2), iVar3 != 0)) {
    puVar4 = (uint *)(iVar2 + 0xc);
    bVar1 = *(byte *)(iVar2 + 10);
    if ((bVar1 & 0xf) != 0) {
      iVar2 = 0;
      do {
        if ((*(byte *)((int)puVar4 + 1) & 8) != 0) {
          if ((*(byte *)((int)puVar4 + 1) & 0x80) == 0) {
            uVar5 = 0x1068;
            FUN_1068_070a(0,(*(byte *)((int)puVar4 + 1) & 4) >> 2,puVar4[3],puVar4[4],puVar4[2],
                          *puVar4 & 0x3ff);
          }
          else {
            uVar5 = 0x1068;
            iVar3 = FUN_1068_0000(puVar4[3],puVar4[4],puVar4[2],*puVar4 & 0x3ff,puVar4[1] >> 2,
                                  (undefined2 *)&DAT_10d8_4dec,(undefined2 *)&DAT_10d8_4f1e);
            if (iVar3 == 0) break;
          }
        }
        puVar4 = puVar4 + 5;
        iVar2 = iVar2 + 1;
      } while (iVar2 < (int)(bVar1 & 0xf));
    }
  }
  LOCALUNLOCK(uVar5,param_2,uVar6);
  return;
}


