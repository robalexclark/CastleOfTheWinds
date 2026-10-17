// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:134c; signature and types are provisional.
// Calls: [FUN_1080_0000, FUN_1080_070a, FUN_1068_14de, FUN_1068_1956, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1020_0ed0, FUN_1008_3168]

void __stdcall16far FUN_1068_134c(undefined2 param_1,undefined2 param_2)

{
  byte bVar1;
  int iVar2;
  int iVar3;
  uint *puVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  undefined2 local_8;
  
  uVar5 = 0x2cf0;
  uVar6 = param_2;
  iVar2 = LOCALLOCK();
  local_8 = 0;
  iVar3 = FUN_1068_14de(param_1,param_2);
  if (iVar3 != 0) {
    if (((*(byte *)(iVar2 + 9) & 1) == 0) && ((*(byte *)(iVar2 + 8) & 0xc0) == 0x80)) {
      FUN_1068_1956(1,iVar2);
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
              uVar5 = 0x1080;
              FUN_1080_070a(local_8,0,puVar4[3],puVar4[4],puVar4[2],*puVar4 & 0x3ff);
            }
            else {
              uVar5 = 0x1080;
              iVar3 = FUN_1080_0000(puVar4[3],puVar4[4],puVar4[2],*puVar4 & 0x3ff,puVar4[1] >> 2,
                                    (undefined2 *)&DAT_10f8_4ce6,(undefined2 *)&DAT_10f8_4e1e);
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


