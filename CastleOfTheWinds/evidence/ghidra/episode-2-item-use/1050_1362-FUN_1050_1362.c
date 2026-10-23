// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:1362; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK, FUN_1050_14f4, FUN_1050_196c, FUN_1068_0000, FUN_1068_070a]
// Callers: [FUN_10c8_0ed2, FUN_1008_3168]

void __stdcall16far FUN_1050_1362(undefined2 param_1,undefined2 param_2)

{
  byte bVar1;
  int iVar2;
  int iVar3;
  uint *puVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  undefined2 local_8;
  
  uVar5 = 0x32f0;
  uVar6 = param_2;
  iVar2 = LOCALLOCK();
  local_8 = 0;
  iVar3 = FUN_1050_14f4(param_1,param_2);
  if (iVar3 != 0) {
    if (((*(byte *)(iVar2 + 9) & 1) == 0) && ((*(byte *)(iVar2 + 8) & 0xc0) == 0x80)) {
      FUN_1050_196c(1,iVar2);
      local_8 = 1;
    }
    if ((*(byte *)(iVar2 + 8) & 1) != 0) {
      puVar4 = (uint *)(iVar2 + 0xc);
      bVar1 = *(byte *)(iVar2 + 10);
      if ((bVar1 & 0xf) != 0) {
        iVar2 = 0;
        do {
          if ((*(byte *)((int)puVar4 + 1) & 4) != 0) {
            if ((*(byte *)((int)puVar4 + 1) & 0x80) == 0) {
              uVar5 = 0x1068;
              FUN_1068_070a(local_8,0,puVar4[3],puVar4[4],puVar4[2],*puVar4 & 0x3ff);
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
  }
  LOCALUNLOCK(uVar5,param_2,uVar6);
  return;
}


