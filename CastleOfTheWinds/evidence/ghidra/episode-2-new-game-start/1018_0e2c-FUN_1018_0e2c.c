// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1018:0e2c; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, USER::GETACTIVEWINDOW, KERNEL::LOCALUNLOCK, FUN_1010_0522, FUN_1010_01fa, FUN_1040_1faa, GDI::CREATECOMPATIBLEDC, FUN_1040_1cd0, USER::CREATEICON, GDI::GETOBJECT, FUN_1010_00bc, GDI::DELETEOBJECT, FUN_1040_1f56, USER::GETDC, GDI::CREATEDIBITMAP, FUN_1010_01e0, FUN_1010_08d8, USER::RELEASEDC, GDI::GETBITMAPBITS, GDI::DELETEDC, USER::MESSAGEBOX]
// Callers: [FUN_1098_0ba6, CREATECHARDLGPROC]

int __stdcall16far FUN_1018_0e2c(undefined2 param_1,char *param_2)

{
  uint *puVar1;
  char *pcVar2;
  char *pcVar3;
  int iVar4;
  int *piVar5;
  int iVar6;
  int iVar7;
  uint uVar8;
  uint uVar9;
  int unaff_BP;
  char *pcVar10;
  undefined2 uVar11;
  undefined2 uVar12;
  undefined2 unaff_SS;
  int iVar13;
  char local_178 [256];
  byte local_78 [48];
  undefined1 local_48 [4];
  int local_44;
  int local_42;
  byte local_40;
  byte local_3f;
  undefined1 local_3a [4];
  int local_36;
  int local_34;
  byte local_32;
  byte local_31;
  int local_2c;
  int local_2a;
  int local_28;
  int *local_26;
  int local_24;
  undefined2 *local_22;
  uint local_20;
  int local_1e;
  int local_1c;
  int local_1a;
  undefined2 local_18;
  undefined2 local_16;
  undefined2 local_14;
  int local_12;
  int local_c;
  undefined2 local_8;
  byte *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_28 = 0;
  local_2c = 0;
  local_22 = (undefined2 *)0x0;
  local_26 = (int *)0x0;
  local_1e = 0;
  local_24 = 0;
  local_2a = 0;
  local_1c = FUN_1010_01e0(param_2,0x1c0);
  if (local_1c == 0) {
    uVar11 = 0x1010;
    iVar4 = FUN_1010_08d8(param_2,0x1c3);
    uVar8 = 0xffff;
    pcVar10 = param_2;
    do {
      if (uVar8 == 0) break;
      uVar8 = uVar8 - 1;
      pcVar2 = pcVar10;
      pcVar10 = pcVar10 + 1;
    } while (*pcVar2 != '\0');
    if (~uVar8 - 1 == iVar4) {
      FUN_1040_1cd0(0x100,local_178);
      pcVar10 = local_178;
      uVar8 = 0xffff;
      do {
        if (uVar8 == 0) break;
        uVar8 = uVar8 - 1;
        pcVar2 = param_2;
        param_2 = param_2 + 1;
      } while (*pcVar2 != '\0');
      uVar8 = ~uVar8;
      param_2 = param_2 + -uVar8;
      iVar4 = -1;
      do {
        if (iVar4 == 0) break;
        iVar4 = iVar4 + -1;
        pcVar2 = pcVar10;
        pcVar10 = pcVar10 + 1;
      } while (*pcVar2 != '\0');
      pcVar10 = pcVar10 + -1;
      for (uVar9 = uVar8 >> 1; uVar9 != 0; uVar9 = uVar9 - 1) {
        pcVar3 = pcVar10;
        pcVar10 = pcVar10 + 2;
        pcVar2 = param_2;
        param_2 = param_2 + 2;
        *(undefined2 *)pcVar3 = *(undefined2 *)pcVar2;
      }
      for (uVar8 = (uint)((uVar8 & 1) != 0); uVar8 != 0; uVar8 = uVar8 - 1) {
        pcVar3 = pcVar10;
        pcVar10 = pcVar10 + 1;
        pcVar2 = param_2;
        param_2 = param_2 + 1;
        *pcVar3 = *pcVar2;
      }
      uVar11 = 0x1010;
      local_1c = FUN_1010_01e0(local_178,0x1c6);
      if (local_1c != 0) goto LAB_1018_0ee1;
    }
  }
  else {
LAB_1018_0ee1:
    uVar11 = 0x1010;
    FUN_1010_01fa(&local_20,2,1,local_1c);
    if (local_20 == 0) {
      uVar11 = 0x1010;
      FUN_1010_01fa(&local_20,2,1,local_1c);
      if (local_20 == 1) {
        uVar11 = 0x1010;
        FUN_1010_01fa(&local_20,2,1,local_1c);
        if (local_20 < 3) {
          uVar11 = 0x1010;
          FUN_1010_01fa(local_78,0x10,local_20,local_1c);
          iVar4 = (DAT_10d8_4236 - 0x10 & -(uint)(DAT_10d8_4236 < 0x10)) + 0x10;
          uVar8 = 0;
          local_6 = local_78;
          if (local_20 != 0) {
            local_c = iVar4;
            do {
              if (local_6[2] == (byte)iVar4) break;
              local_6 = local_6 + 0x10;
              uVar8 = uVar8 + 1;
            } while (uVar8 < local_20);
          }
          if (uVar8 != local_20) {
            if (iVar4 == 0x10) {
              local_12 = 4;
            }
            else if (iVar4 == 8) {
              local_12 = 3;
            }
            else {
              local_12 = 1;
            }
            uVar11 = 0x1040;
            local_28 = FUN_1040_1f56(*(undefined2 *)(local_6 + 8),0x42);
            if (local_28 != 0) {
              piVar5 = (int *)LOCALLOCK(0x1040,local_28);
              local_8 = 0x10d8;
              FUN_1010_0522(local_1c,*(undefined2 *)(local_6 + 0xc),*(undefined2 *)(local_6 + 0xe),0
                           );
              uVar11 = 0x1010;
              iVar6 = FUN_1010_01fa(piVar5,1,*(undefined2 *)(local_6 + 8),local_1c);
              if (iVar6 == *(int *)(local_6 + 8)) {
                uVar11 = 0x32f0;
                iVar6 = GETDC(0x1010,0);
                local_24 = iVar6;
                if (iVar6 != 0) {
                  puVar1 = (uint *)(piVar5 + 5);
                  uVar8 = *puVar1;
                  *puVar1 = *puVar1 >> 1;
                  piVar5[4] = (int)(CONCAT12((uVar8 & 1) != 0,piVar5[4]) >> 1);
                  iVar4 = (int)piVar5 + iVar4 * 4 + *piVar5;
                  local_1a = iVar4 + ((uint)local_6[1] * (uint)*local_6 * local_12 >> 3);
                  local_18 = local_8;
                  uVar11 = 0x32f0;
                  iVar4 = CREATEDIBITMAP(0x32f0,0,piVar5,local_8,iVar4,local_8,4,0,piVar5,local_8);
                  local_1e = iVar4;
                  if (iVar4 != 0) {
                    GETOBJECT(0x32f0,local_3a,unaff_SS,0xe);
                    iVar7 = (uint)local_32 * (uint)local_31 * local_36 * local_34;
                    uVar11 = 0x1040;
                    local_22 = (undefined2 *)FUN_1040_1f56(iVar7,0x42);
                    if (local_22 != (undefined2 *)0x0) {
                      iVar13 = local_1e;
                      GETBITMAPBITS(0x1040,*local_22,0x10d8,iVar7,0);
                      DELETEOBJECT(0x32f0,local_1e,iVar13,iVar4,iVar6);
                      local_1e = 0;
                      piVar5[7] = 1;
                      *(undefined1 *)(piVar5 + 0x14) = 0;
                      *(undefined1 *)(piVar5 + 0x15) = 0;
                      *(undefined1 *)((int)piVar5 + 0x29) = 0;
                      *(undefined1 *)(piVar5 + 0x16) = 0xff;
                      *(undefined1 *)(piVar5 + 0x17) = 0xff;
                      *(undefined1 *)((int)piVar5 + 0x2d) = 0xff;
                      uVar11 = 0x32f0;
                      local_2a = CREATECOMPATIBLEDC(0x32f0,local_24);
                      if (local_2a != 0) {
                        uVar11 = 0x32f0;
                        local_1e = CREATEDIBITMAP(0x32f0,0,piVar5,local_8,local_1a,local_18,4,0,
                                                  piVar5,local_8);
                        if (local_1e != 0) {
                          GETOBJECT(0x32f0,local_48,unaff_SS,0xe);
                          local_12 = (uint)local_40 * (uint)local_3f * local_44 * local_42;
                          uVar11 = 0x1040;
                          local_26 = (int *)FUN_1040_1f56(local_12,0x42);
                          if (local_26 != (int *)0x0) {
                            local_16 = *local_22;
                            local_14 = 0x10d8;
                            local_1a = *local_26;
                            local_18 = 0x10d8;
                            GETBITMAPBITS(0x1040,local_1a,0x10d8,local_12,0);
                            uVar11 = 0x32f0;
                            local_2c = CREATEICON(0x32f0,local_16,local_14,local_1a,local_18,
                                                  local_31,local_32,local_6[1],*local_6);
                            if (local_2c != 0) goto LAB_1018_11cc;
                          }
                        }
                      }
                    }
                  }
                }
              }
            }
          }
        }
      }
    }
  }
  GETACTIVEWINDOW(uVar11);
  MESSAGEBOX(0x32f0,0,0xb8,0x10d8,0x1c9,0x10d8);
LAB_1018_11cc:
  uVar11 = 0x32f0;
  if (local_22 != (undefined2 *)0x0) {
    uVar11 = 0x1040;
    FUN_1040_1faa(local_22);
  }
  if (local_26 != (int *)0x0) {
    uVar11 = 0x1040;
    FUN_1040_1faa(local_26);
  }
  uVar12 = uVar11;
  if (local_24 != 0) {
    uVar12 = 0x32f0;
    RELEASEDC(uVar11,local_24);
  }
  uVar11 = uVar12;
  if (local_2a != 0) {
    uVar11 = 0x32f0;
    DELETEDC(uVar12,local_2a);
  }
  uVar12 = uVar11;
  if (local_1e != 0) {
    uVar12 = 0x32f0;
    DELETEOBJECT(uVar11,local_1e);
  }
  if (local_28 != 0) {
    LOCALUNLOCK(uVar12,local_28);
    FUN_1040_1faa(local_28);
  }
  if (local_1c != 0) {
    FUN_1010_00bc(local_1c);
  }
  return local_2c;
}


