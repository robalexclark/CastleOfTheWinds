// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:0bb6; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, FUN_1040_0f54, FUN_1040_0f9e, FUN_1078_0ed4, FUN_1068_0618, FUN_1040_031a, FUN_1068_02e4, FUN_1000_1e2a, KERNEL::LOCALLOCK, FUN_1080_1d9a, FUN_1030_0546, FUN_1040_0ff4]
// Callers: [FUN_1028_16aa, FUN_1028_0d36, FUN_1020_04a4, FUN_1028_08b2, FUN_10c8_0ed2, FUN_1028_0000, FUN_1028_09f8, FUN_1028_0b12, FUN_1020_10ce, FUN_1090_00e4, FUN_1050_1538, FUN_1020_0f62, FUN_1090_0332]

bool __stdcall16far FUN_1040_0bb6(int param_1,uint param_2)

{
  uint *puVar1;
  int *piVar2;
  uint uVar3;
  uint uVar4;
  uint uVar5;
  uint uVar6;
  int iVar7;
  uint uVar8;
  int *piVar9;
  bool bVar10;
  undefined2 *puVar11;
  uint local_10;
  int *local_e;
  int *local_c;
  
  uVar6 = param_2;
  if (param_1 != 0) {
    uVar6 = 0x32;
  }
  uVar4 = param_2 + DAT_10d8_3d0a;
  uVar8 = DAT_10d8_3d0c + CARRY2(param_2,DAT_10d8_3d0a);
  local_10 = 0;
  if (param_2 == 0) {
    bVar10 = true;
  }
  else {
    DAT_10d8_4e2e = 0;
    uVar5 = uVar4;
    uVar3 = uVar8;
    if (DAT_10d8_4fd2 != (undefined2 *)0x0) {
      puVar11 = DAT_10d8_4fd2;
      local_e = (int *)LOCALLOCK();
LAB_1040_0c14:
      uVar5 = DAT_10d8_3d0a + uVar6;
      DAT_10d8_3d0c = DAT_10d8_3d0c + CARRY2(DAT_10d8_3d0a,uVar6);
      DAT_10d8_3d0a = uVar5;
      if ((uVar8 <= DAT_10d8_3d0c) && ((DAT_10d8_3d0c != uVar8 || (uVar4 < uVar5)))) {
        DAT_10d8_3d0a = uVar4;
        DAT_10d8_3d0c = uVar8;
      }
LAB_1040_0c41:
      local_c = local_e + *local_e + 2;
      piVar9 = local_e + 2;
      do {
        if (local_c <= piVar9) {
LAB_1040_0c89:
          uVar5 = FUN_1040_0ff4(puVar11);
          local_10 = local_10 | uVar5;
          uVar5 = DAT_10d8_3d0a;
          uVar3 = DAT_10d8_3d0c;
          if (((param_1 != 0) && (local_10 != 0)) ||
             ((uVar8 <= DAT_10d8_3d0c && ((uVar8 < DAT_10d8_3d0c || (uVar4 <= DAT_10d8_3d0a))))))
          break;
          goto LAB_1040_0c14;
        }
        uVar5 = FUN_1078_0ed4(0,0,0,1,*piVar9);
        if ((uVar5 & 1) != 0) {
          local_10 = local_10 | 1;
        }
        if (DAT_10d8_4fce == '\x04') goto LAB_1040_0c89;
        if ((uVar5 & 2) != 0) goto LAB_1040_0cb2;
        piVar9 = piVar9 + 1;
      } while( true );
    }
LAB_1040_0ce9:
    DAT_10d8_3d0c = uVar3;
    DAT_10d8_3d0a = uVar5;
    if ((uVar4 != DAT_10d8_3d0a) || (uVar8 != DAT_10d8_3d0c)) {
      param_2 = param_2 + (DAT_10d8_3d0a - uVar4);
    }
    FUN_1030_0546(3);
    if (DAT_10d8_4fce == '\x04') {
      if (DAT_10d8_4fd2 != (undefined2 *)0x0) {
        LOCALUNLOCK(0x1030,DAT_10d8_4fd2);
      }
      bVar10 = false;
    }
    else {
      if ((DAT_10d8_3d0c == 0xffff) && (0xf000 < DAT_10d8_3d0a)) {
        bVar10 = 0xefff < DAT_10d8_3d0a;
        DAT_10d8_3d0a = DAT_10d8_3d0a + 0x1000;
        DAT_10d8_3d0c = bVar10 - 1;
        if (DAT_10d8_4fd2 != (undefined2 *)0x0) {
          for (piVar9 = local_e + 2; piVar9 < local_c; piVar9 = piVar9 + 1) {
            iVar7 = *(int *)*piVar9;
            puVar1 = (uint *)(iVar7 + 0xe);
            uVar6 = *puVar1;
            *puVar1 = *puVar1 + 0x1000;
            piVar2 = (int *)(iVar7 + 0x10);
            *piVar2 = *piVar2 + (uint)(0xefff < uVar6);
          }
        }
      }
      if (DAT_10d8_4fd2 != (undefined2 *)0x0) {
        LOCALUNLOCK(0x1030,DAT_10d8_4fd2);
      }
      uVar6 = (uint)DAT_10d8_4d5e;
      DAT_10d8_4d5e = (byte)((ulong)(uVar6 + param_2) % 10);
      uVar6 = (uVar6 + param_2) / 10;
      if (uVar6 != 0) {
        uVar6 = DAT_10d8_4d5d + uVar6;
        DAT_10d8_4d5d = (byte)((ulong)uVar6 % 5);
        uVar6 = uVar6 / 5;
        if (uVar6 != 0) {
          FUN_1068_0618(uVar6,0x40e);
          iVar7 = DAT_10d8_0410;
          uVar4 = (uint)DAT_10d8_4d5c;
          DAT_10d8_4d5c = (byte)((ulong)(uVar4 + uVar6) % 0xc);
          uVar6 = (uVar4 + uVar6) / 0xc;
          if (uVar6 != 0) {
            FUN_1068_02e4(uVar6,(undefined2 *)&DAT_10d8_4dec,(undefined2 *)&DAT_10d8_4f1e);
            FUN_1068_02e4(uVar6,(undefined2 *)&DAT_10d8_425a,(undefined2 *)&DAT_10d8_4ee6);
            if (iVar7 != DAT_10d8_0410) {
              local_10 = 1;
            }
            FUN_1068_0618(uVar6,0x40c);
            if (DAT_10d8_4e02 < (int)DAT_10d8_4e04) {
              DAT_10d8_4e02 =
                   ((DAT_10d8_4e02 + uVar6) - DAT_10d8_4e04 &
                   -(uint)(DAT_10d8_4e02 + uVar6 < DAT_10d8_4e04)) + DAT_10d8_4e04;
              FUN_1030_0546(0);
            }
            uVar4 = (uint)DAT_10d8_4d5b;
            DAT_10d8_4d5b = (byte)((ulong)(uVar4 + uVar6) % 10);
            uVar6 = (uVar4 + uVar6) / 10;
            if (uVar6 != 0) {
              FUN_1040_0f9e();
              uVar6 = DAT_10d8_4d5a + uVar6;
              DAT_10d8_4d5a = (byte)((ulong)uVar6 % 6);
              uVar6 = uVar6 / 6;
              if (uVar6 != 0) {
                FUN_1040_0f54();
                if (DAT_10d8_4e06 < DAT_10d8_4e08) {
                  iVar7 = DAT_10d8_4e06 + 1;
                  if (((DAT_10d8_4fcf & 0x40) != 0) && (iVar7 < DAT_10d8_4e08)) {
                    iVar7 = DAT_10d8_4e06 + 2;
                  }
                  DAT_10d8_4e06 = iVar7;
                  FUN_1030_0546(1);
                }
                iVar7 = *(int *)(DAT_10d8_0096 * 0x24 + 0x3d98);
                uVar4 = (iVar7 - 10U & -(uint)(iVar7 + 10U < 0x14)) + 0x14;
                if ((iVar7 != 0) &&
                   ((DAT_10d8_4fd2 == (undefined2 *)0x0 || (*(uint *)*DAT_10d8_4fd2 < uVar4)))) {
                  DAT_10d8_4fcf = DAT_10d8_4fcf | 0x80;
                  FUN_1080_1d9a();
                  iVar7 = FUN_1040_031a(2);
                  if ((iVar7 != 0) && (*(uint *)*DAT_10d8_4fd2 < uVar4)) {
                    FUN_1080_1d9a();
                  }
                  DAT_10d8_4fcf = DAT_10d8_4fcf & 0x7f;
                }
                uVar6 = DAT_10d8_4d59 + uVar6;
                DAT_10d8_4d59 = (byte)((ulong)uVar6 % 0x18);
                DAT_10d8_4d58 = DAT_10d8_4d58 + (char)((ulong)uVar6 / 0x18);
              }
            }
          }
        }
      }
      if (local_10 != 0) {
        FUN_1000_1e2a();
      }
      bVar10 = local_10 == 0;
    }
  }
  return bVar10;
LAB_1040_0cb2:
  uVar5 = uVar4;
  uVar3 = uVar8;
  if (DAT_10d8_4fd2 == (undefined2 *)0x0) goto LAB_1040_0ce9;
  LOCALUNLOCK(0x1078,DAT_10d8_4fd2);
  local_e = (int *)LOCALLOCK(0x32f0,DAT_10d8_4fd2);
  goto LAB_1040_0c41;
}


