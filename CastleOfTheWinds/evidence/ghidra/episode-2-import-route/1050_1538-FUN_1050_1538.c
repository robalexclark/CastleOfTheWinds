// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:1538; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1050_0066, FUN_1040_0bb6, FUN_1068_070a, KERNEL::LOCALUNLOCK, FUN_1068_0000, FUN_1058_2bd2, FUN_1040_10b6, FUN_1050_196c, FUN_10d0_049e, FUN_1030_0298, FUN_10c8_1b54, FUN_1050_06d2, FUN_10d0_08d4]
// Callers: [WNDPROC]

void __stdcall16far FUN_1050_1538(uint param_1)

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
    local_e = DAT_10d8_4ef0;
    local_c = *(undefined2 *)(param_1 * 5 + *DAT_10d8_4ef0 + 0x2b);
  }
  else {
    local_e = (int *)*(undefined2 *)(*DAT_10d8_4ef0 + 0x3f);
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
  uVar9 = 0x1050;
  if ((puVar3[8] & 4) == 0) {
    uVar5 = 0x13c;
LAB_1050_16ff:
    uVar9 = 0x1030;
    FUN_1030_0298(1,uVar5);
  }
  else {
    if ((puVar3[8] & 0x20) != 0) {
      if ((*(uint *)(puVar3 + 0xe) & 0xfffc) == 0) {
        puVar3[9] = puVar3[9] | 1;
        FUN_10d0_049e(uVar6);
        uVar5 = 0x291;
        goto LAB_1050_16ff;
      }
      *(int *)(puVar3 + 0xe) = *(int *)(puVar3 + 0xe) + -4;
      FUN_1058_2bd2(puVar3);
      uVar9 = 0x10d0;
      FUN_10d0_049e(uVar6);
      if (DAT_10d8_4fce == '\x02') {
        uVar9 = 0x10d0;
        FUN_10d0_08d4();
      }
    }
    if ((bVar1 & 0xf) != 0) {
      iVar8 = 0;
      do {
        if ((*(byte *)((int)puVar7 + 1) & 0x10) != 0) {
          if ((*(byte *)((int)puVar7 + 1) & 0x40) != 0) {
            if ((DAT_10d8_3d0c < puVar7[4]) ||
               ((DAT_10d8_3d0c <= puVar7[4] && (DAT_10d8_3d0a <= puVar7[3])))) {
              uVar9 = 0x1030;
              FUN_1030_0298(1,0x323);
              goto LAB_1050_16eb;
            }
            lVar2 = (ulong)(puVar7[1] >> 2) * 36000 + CONCAT22(DAT_10d8_3d0c,DAT_10d8_3d0a);
            puVar7[3] = (uint)lVar2;
            puVar7[4] = (uint)((ulong)lVar2 >> 0x10);
          }
          if ((*(byte *)((int)puVar7 + 1) & 0x80) == 0) {
            DAT_10d8_4d2e = local_c;
            uVar9 = 0x1068;
            FUN_1068_070a(1,0,puVar7[3],puVar7[4],puVar7[2],*puVar7 & 0x3ff);
            DAT_10d8_4d2e = 0;
          }
          else {
            uVar9 = 0x1068;
            iVar4 = FUN_1068_0000(puVar7[3],puVar7[4],puVar7[2],*puVar7 & 0x3ff,puVar7[1] >> 2,
                                  (undefined2 *)&DAT_10d8_4dec,(undefined2 *)&DAT_10d8_4f1e);
            if (iVar4 == 0) break;
          }
        }
LAB_1050_16eb:
        puVar7 = puVar7 + 5;
        iVar8 = iVar8 + 1;
      } while (iVar8 < (int)(bVar1 & 0xf));
    }
  }
  if (((puVar3[8] & 0xc0) == 0x40) && (FUN_1050_196c(2,puVar3), (puVar3[8] & 0x10) == 0)) {
    uVar9 = 0x10d0;
    FUN_10d0_049e(uVar6);
  }
  if ((puVar3[8] & 0x10) == 0) {
    LOCALUNLOCK(uVar9,local_c);
  }
  else {
    LOCALUNLOCK(uVar9,local_c);
    FUN_1050_06d2(0xffff,local_e,local_c);
    FUN_1050_0066(local_c);
    FUN_10d0_049e();
    if (DAT_10d8_4fce == '\x02') {
      FUN_10d0_08d4();
    }
  }
  if (DAT_10d8_4fce == '\x02') {
    FUN_10d0_08d4();
    FUN_10c8_1b54();
  }
  if (DAT_10d8_0238 == 0) {
    uVar6 = FUN_1040_10b6(local_8,0);
    FUN_1040_0bb6(0,uVar6);
  }
  else {
    DAT_10d8_023c = FUN_1040_10b6(local_8,0);
  }
  return;
}


