// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:0bb0; signature and types are provisional.
// Calls: [FUN_1090_07a4, FUN_1058_0fa0, KERNEL::LOCALLOCK, FUN_1058_0f56, FUN_1098_133a, FUN_1048_057e, FUN_1058_0314, KERNEL::LOCALUNLOCK, FUN_1080_02e4, FUN_1000_1e46, FUN_1058_0ff6, FUN_1080_0618]
// Callers: [FUN_1038_0f62, FUN_1040_088e, FUN_1040_0d12, FUN_1038_04a4, FUN_10a8_00e4, FUN_1040_09d4, FUN_1020_0ed0, FUN_1040_0000, FUN_1068_1522, FUN_1040_1686, FUN_10a8_0332, FUN_1038_10ce, FUN_1040_0aee]

bool __stdcall16far FUN_1058_0bb0(int param_1,uint param_2)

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
  uVar4 = param_2 + DAT_10f8_3cfa;
  uVar8 = DAT_10f8_3cfc + CARRY2(param_2,DAT_10f8_3cfa);
  local_10 = 0;
  if (param_2 == 0) {
    bVar10 = true;
  }
  else {
    DAT_10f8_4d28 = 0;
    uVar5 = uVar4;
    uVar3 = uVar8;
    if (DAT_10f8_4eba != (undefined2 *)0x0) {
      puVar11 = DAT_10f8_4eba;
      local_e = (int *)LOCALLOCK();
LAB_1058_0c0e:
      uVar5 = DAT_10f8_3cfa + uVar6;
      DAT_10f8_3cfc = DAT_10f8_3cfc + CARRY2(DAT_10f8_3cfa,uVar6);
      DAT_10f8_3cfa = uVar5;
      if ((uVar8 <= DAT_10f8_3cfc) && ((DAT_10f8_3cfc != uVar8 || (uVar4 < uVar5)))) {
        DAT_10f8_3cfa = uVar4;
        DAT_10f8_3cfc = uVar8;
      }
LAB_1058_0c3b:
      local_c = local_e + *local_e + 2;
      piVar9 = local_e + 2;
      do {
        if (local_c <= piVar9) {
LAB_1058_0c83:
          uVar5 = FUN_1058_0ff6(puVar11);
          local_10 = local_10 | uVar5;
          uVar5 = DAT_10f8_3cfa;
          uVar3 = DAT_10f8_3cfc;
          if (((param_1 != 0) && (local_10 != 0)) ||
             ((uVar8 <= DAT_10f8_3cfc && ((uVar8 < DAT_10f8_3cfc || (uVar4 <= DAT_10f8_3cfa))))))
          break;
          goto LAB_1058_0c0e;
        }
        uVar5 = FUN_1090_07a4(0,0,0,1,*piVar9);
        if ((uVar5 & 1) != 0) {
          local_10 = local_10 | 1;
        }
        if (DAT_10f8_4eb6 == '\x04') goto LAB_1058_0c83;
        if ((uVar5 & 2) != 0) goto LAB_1058_0cac;
        piVar9 = piVar9 + 1;
      } while( true );
    }
LAB_1058_0ce3:
    DAT_10f8_3cfc = uVar3;
    DAT_10f8_3cfa = uVar5;
    if ((uVar4 != DAT_10f8_3cfa) || (uVar8 != DAT_10f8_3cfc)) {
      param_2 = param_2 + (DAT_10f8_3cfa - uVar4);
    }
    FUN_1048_057e(3);
    if (DAT_10f8_4eb6 == '\x04') {
      if (DAT_10f8_4eba != (undefined2 *)0x0) {
        LOCALUNLOCK(0x1048,DAT_10f8_4eba);
      }
      bVar10 = false;
    }
    else {
      if ((DAT_10f8_3cfc == 0xffff) && (0xf000 < DAT_10f8_3cfa)) {
        bVar10 = 0xefff < DAT_10f8_3cfa;
        DAT_10f8_3cfa = DAT_10f8_3cfa + 0x1000;
        DAT_10f8_3cfc = bVar10 - 1;
        if (DAT_10f8_4eba != (undefined2 *)0x0) {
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
      if (DAT_10f8_4eba != (undefined2 *)0x0) {
        LOCALUNLOCK(0x1048,DAT_10f8_4eba);
      }
      uVar6 = (uint)DAT_10f8_4c58;
      DAT_10f8_4c58 = (byte)((ulong)(uVar6 + param_2) % 10);
      uVar6 = (uVar6 + param_2) / 10;
      if (uVar6 != 0) {
        uVar6 = DAT_10f8_4c57 + uVar6;
        DAT_10f8_4c57 = (byte)((ulong)uVar6 % 5);
        uVar6 = uVar6 / 5;
        if (uVar6 != 0) {
          FUN_1080_0618(uVar6,0x506);
          iVar7 = DAT_10f8_0508;
          uVar4 = (uint)DAT_10f8_4c56;
          DAT_10f8_4c56 = (byte)((ulong)(uVar4 + uVar6) % 0xc);
          uVar6 = (uVar4 + uVar6) / 0xc;
          if (uVar6 != 0) {
            FUN_1080_02e4(uVar6,(undefined2 *)&DAT_10f8_4ce6,(undefined2 *)&DAT_10f8_4e1e);
            FUN_1080_02e4(uVar6,(undefined2 *)&DAT_10f8_4154,(undefined2 *)&DAT_10f8_4de0);
            if (iVar7 != DAT_10f8_0508) {
              local_10 = 1;
            }
            FUN_1080_0618(uVar6,0x504);
            if (DAT_10f8_4cfc < (int)DAT_10f8_4cfe) {
              DAT_10f8_4cfc =
                   ((DAT_10f8_4cfc + uVar6) - DAT_10f8_4cfe &
                   -(uint)(DAT_10f8_4cfc + uVar6 < DAT_10f8_4cfe)) + DAT_10f8_4cfe;
              FUN_1048_057e(0);
            }
            uVar4 = (uint)DAT_10f8_4c55;
            DAT_10f8_4c55 = (byte)((ulong)(uVar4 + uVar6) % 10);
            uVar6 = (uVar4 + uVar6) / 10;
            if (uVar6 != 0) {
              FUN_1058_0fa0();
              uVar6 = DAT_10f8_4c54 + uVar6;
              DAT_10f8_4c54 = (byte)((ulong)uVar6 % 6);
              uVar6 = uVar6 / 6;
              if (uVar6 != 0) {
                FUN_1058_0f56();
                if (DAT_10f8_4d00 < DAT_10f8_4d02) {
                  iVar7 = DAT_10f8_4d00 + 1;
                  if (((DAT_10f8_4eb7 & 0x40) != 0) && (iVar7 < DAT_10f8_4d02)) {
                    iVar7 = DAT_10f8_4d00 + 2;
                  }
                  DAT_10f8_4d00 = iVar7;
                  FUN_1048_057e(1);
                }
                iVar7 = *(int *)(DAT_10f8_0096 * 0x24 + 0x3d88);
                uVar8 = iVar7 + 10;
                uVar4 = (DAT_10f8_4c60 + 10) * 2;
                uVar4 = (uVar8 + (DAT_10f8_4c60 + 10) * -2 & -(uint)(uVar8 < uVar4)) + uVar4;
                if ((iVar7 != 0) &&
                   ((DAT_10f8_4eba == (undefined2 *)0x0 || (*(uint *)*DAT_10f8_4eba < uVar4)))) {
                  DAT_10f8_4eb7 = DAT_10f8_4eb7 | 0x80;
                  FUN_1098_133a();
                  iVar7 = FUN_1058_0314(2);
                  if ((iVar7 != 0) && (*(uint *)*DAT_10f8_4eba < uVar4)) {
                    FUN_1098_133a();
                  }
                  DAT_10f8_4eb7 = DAT_10f8_4eb7 & 0x7f;
                }
                uVar6 = DAT_10f8_4c53 + uVar6;
                DAT_10f8_4c53 = (byte)((ulong)uVar6 % 0x18);
                DAT_10f8_4c52 = DAT_10f8_4c52 + (char)((ulong)uVar6 / 0x18);
              }
            }
          }
        }
      }
      if (local_10 != 0) {
        FUN_1000_1e46();
      }
      bVar10 = local_10 == 0;
    }
  }
  return bVar10;
LAB_1058_0cac:
  uVar5 = uVar4;
  uVar3 = uVar8;
  if (DAT_10f8_4eba == (undefined2 *)0x0) goto LAB_1058_0ce3;
  LOCALUNLOCK(0x1090,DAT_10f8_4eba);
  local_e = (int *)LOCALLOCK(0x2cf0,DAT_10f8_4eba);
  goto LAB_1058_0c3b;
}


