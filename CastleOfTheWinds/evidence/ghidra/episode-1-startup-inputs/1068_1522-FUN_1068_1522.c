// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:1522; signature and types are provisional.
// Calls: [FUN_1080_070a, FUN_1068_06d4, FUN_1058_10b8, FUN_1048_0298, FUN_1028_04c4, FUN_1020_1b56, FUN_1028_08fa, KERNEL::LOCALLOCK, FUN_1080_0000, KERNEL::LOCALUNLOCK, FUN_1068_0066, FUN_1068_1956, FUN_1058_0bb0, FUN_1070_2c00]
// Callers: [WNDPROC]

void __stdcall16far FUN_1068_1522(uint param_1)

{
  byte bVar1;
  long lVar2;
  undefined1 *puVar3;
  int iVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  uint *puVar7;
  int iVar8;
  undefined2 uVar9;
  int *local_e;
  undefined2 local_c;
  undefined2 local_8;
  
  if (param_1 < 0xf) {
    local_e = DAT_10f8_4dea;
    local_c = *(undefined2 *)(param_1 * 5 + *DAT_10f8_4dea + 0x2b);
  }
  else {
    local_e = (int *)*(undefined2 *)(*DAT_10f8_4dea + 0x3f);
    if (local_e != (int *)0x0) {
      local_c = *(undefined2 *)(*local_e + param_1 * 5 + -0x20);
    }
  }
  uVar6 = local_c;
  puVar3 = (undefined1 *)LOCALLOCK();
  puVar7 = (uint *)(puVar3 + 0xc);
  bVar1 = puVar3[10];
  switch(*puVar3) {
  case 1:
  case 2:
  case 3:
  case 4:
  case 6:
  case 7:
  case 8:
  case 9:
  case 10:
  case 0xb:
  case 0xc:
  case 0xe:
    local_8 = 100;
    break;
  case 5:
  case 0xd:
    local_8 = 0x32;
    break;
  default:
    local_8 = 0;
    break;
  case 0x11:
    local_8 = 300;
  }
  uVar9 = 0x1068;
  if ((puVar3[8] & 4) == 0) {
    uVar5 = 0x13c;
LAB_1068_16e9:
    uVar9 = 0x1048;
    FUN_1048_0298(1,uVar5);
  }
  else {
    if ((puVar3[8] & 0x20) != 0) {
      if ((*(uint *)(puVar3 + 0xe) & 0xfffc) == 0) {
        puVar3[9] = puVar3[9] | 1;
        FUN_1028_04c4(uVar6);
        uVar5 = 0x291;
        goto LAB_1068_16e9;
      }
      *(int *)(puVar3 + 0xe) = *(int *)(puVar3 + 0xe) + -4;
      FUN_1070_2c00(puVar3);
      uVar9 = 0x1028;
      FUN_1028_04c4(uVar6);
      if (DAT_10f8_4eb6 == '\x02') {
        uVar9 = 0x1028;
        FUN_1028_08fa();
      }
    }
    if ((bVar1 & 0xf) != 0) {
      iVar8 = 0;
      do {
        if ((*(byte *)((int)puVar7 + 1) & 0x10) != 0) {
          if ((*(byte *)((int)puVar7 + 1) & 0x40) != 0) {
            if ((DAT_10f8_3cfc < puVar7[4]) ||
               ((DAT_10f8_3cfc <= puVar7[4] && (DAT_10f8_3cfa <= puVar7[3])))) {
              uVar9 = 0x1048;
              FUN_1048_0298(1,0x323);
              goto LAB_1068_16d5;
            }
            lVar2 = (ulong)(puVar7[1] >> 2) * 36000 + CONCAT22(DAT_10f8_3cfc,DAT_10f8_3cfa);
            puVar7[3] = (uint)lVar2;
            puVar7[4] = (uint)((ulong)lVar2 >> 0x10);
          }
          if ((*(byte *)((int)puVar7 + 1) & 0x80) == 0) {
            DAT_10f8_4c28 = local_c;
            uVar9 = 0x1080;
            FUN_1080_070a(1,0,puVar7[3],puVar7[4],puVar7[2],*puVar7 & 0x3ff);
            DAT_10f8_4c28 = 0;
          }
          else {
            uVar9 = 0x1080;
            iVar4 = FUN_1080_0000(puVar7[3],puVar7[4],puVar7[2],*puVar7 & 0x3ff,puVar7[1] >> 2,
                                  (undefined2 *)&DAT_10f8_4ce6,(undefined2 *)&DAT_10f8_4e1e);
            if (iVar4 == 0) break;
          }
        }
LAB_1068_16d5:
        puVar7 = puVar7 + 5;
        iVar8 = iVar8 + 1;
      } while (iVar8 < (int)(bVar1 & 0xf));
    }
  }
  if (((puVar3[8] & 0xc0) == 0x40) && (FUN_1068_1956(2,puVar3), (puVar3[8] & 0x10) == 0)) {
    uVar9 = 0x1028;
    FUN_1028_04c4(uVar6);
  }
  if ((puVar3[8] & 0x10) == 0) {
    LOCALUNLOCK(uVar9,local_c);
  }
  else {
    LOCALUNLOCK(uVar9,local_c);
    FUN_1068_06d4(0xffff,local_e,local_c);
    FUN_1068_0066(local_c);
    FUN_1028_04c4();
    if (DAT_10f8_4eb6 == '\x02') {
      FUN_1028_08fa();
    }
  }
  if (DAT_10f8_4eb6 == '\x02') {
    FUN_1028_08fa();
    FUN_1020_1b56();
  }
  if (DAT_10f8_032a == 0) {
    uVar6 = FUN_1058_10b8(local_8,0);
    FUN_1058_0bb0(0,uVar6);
  }
  else {
    DAT_10f8_032e = FUN_1058_10b8(local_8,0);
  }
  return;
}


