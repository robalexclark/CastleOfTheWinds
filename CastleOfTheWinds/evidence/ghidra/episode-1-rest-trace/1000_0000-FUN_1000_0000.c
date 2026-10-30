// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1000:0000; signature and types are provisional.
// Calls: [FUN_1008_0af0, USER::GETMESSAGE, USER::DISPATCHMESSAGE, FUN_1008_04ca, USER::TRANSLATEMESSAGE, FUN_1008_03ba, FUN_1008_0448, FUN_1000_1e96, FUN_1008_0000, FUN_1008_2242, USER::UPDATEWINDOW, USER::GETCLIENTRECT, FUN_1060_0000, FUN_1008_0dba, FUN_1058_1d72, FUN_1008_0326, KERNEL::GETWINFLAGS, USER::SETFOCUS, USER::SHOWWINDOW, USER::CREATEWINDOW, FUN_1008_027a]
// Callers: [FUN_1010_0cfa]

/* Title:  Castle of the Winds
   Format: New Executable (NE) Windows
   CRC:    00000000
   
   Program Entry Point (CS:IP):   0003:001a
   Initial Stack Pointer (SS:SP): 0020:0000
   Auto Data Segment Index:       0020
   Initial Heap Size:             2000
   Initial Stack Size:            2000
   Minimum Code Swap Size:        0000
   
   Linker Version:  5.30
   Target OS:       Windows
   Windows Version: 3.0
   
   Program Flags:     02
           Multi Data
   Application Flags: 03
           Windows P.M. API
   Other Flags:       08
    */

undefined2 __stdcall16far FUN_1000_0000(void)

{
  uint uVar1;
  int iVar2;
  int iVar3;
  undefined2 uVar4;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  int in_stack_0000000a;
  undefined2 in_stack_0000000c;
  undefined2 in_stack_0000ff7e;
  undefined2 in_stack_0000ff80;
  undefined2 in_stack_0000ff82;
  undefined1 local_6e [80];
  undefined1 local_1e [4];
  undefined2 local_1a;
  undefined1 local_c [4];
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
                    /* Segment:    1
                       Offset:     000032c0
                       Length:     2532
                       Min Alloc:  2532
                       Flags:      1d50
                           Code
                           Discardable
                           Moveable
                           Preload
                           Impure (Non-shareable)
                        */
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  DAT_10f8_3d28 = in_stack_0000000c;
  uVar1 = GETWINFLAGS();
  if (((uVar1 & 1) == 0) || (in_stack_0000000a != 0)) {
    uVar4 = 0;
  }
  else {
    iVar2 = FUN_1008_04ca();
    if (iVar2 == 0) {
      FUN_1008_0af0();
    }
    else {
      FUN_1008_2242();
      iVar2 = FUN_1008_0000();
      if (iVar2 != 0) {
        FUN_1060_0000(local_6e,0x157);
        iVar2 = CREATEWINDOW(0x1060,0,0,in_stack_0000000c,DAT_10f8_3d26,0,0,0x8000,0,0x8000,0,0xcf,
                             local_6e,unaff_SS,0xb8,0x10f8,unaff_CS);
        if (iVar2 != 0) {
          iVar3 = iVar2;
          SHOWWINDOW(0x2cf0,3);
          UPDATEWINDOW(0x2cf0,iVar2,iVar3);
          uVar4 = DAT_10f8_4cc0;
          GETCLIENTRECT(0x2cf0,local_c,unaff_SS);
          iVar2 = CREATEWINDOW(0x2cf0,0,0,in_stack_0000000c,0,DAT_10f8_4cc0,local_6,0,local_8,0,0,
                               0x9280,0,0,0x102,0x10f8,uVar4);
          if (iVar2 != 0) {
            iVar3 = iVar2;
            SHOWWINDOW(0x2cf0,3);
            UPDATEWINDOW(0x2cf0,iVar2,iVar3);
            iVar3 = FUN_1008_027a();
            if ((((iVar3 != 0) && (iVar3 = FUN_1008_03ba(), iVar3 != 0)) &&
                (iVar3 = FUN_1008_0326(), iVar3 != 0)) &&
               ((iVar3 = FUN_1008_0448(), iVar3 != 0 && (iVar3 = FUN_1008_0dba(), iVar3 != 0)))) {
              SETFOCUS(0x1008,iVar2);
              FUN_1000_1e96(0);
              iVar2 = GETMESSAGE(0x2cf0,0,0,0,local_1e,unaff_SS,iVar2);
              while (iVar2 != 0) {
                TRANSLATEMESSAGE(0x2cf0,local_1e);
                uVar4 = unaff_SS;
                DISPATCHMESSAGE(0x2cf0,local_1e);
                iVar2 = GETMESSAGE(0x2cf0,0,0,0,local_1e,unaff_SS,uVar4);
              }
              return local_1a;
            }
          }
        }
      }
    }
    in_stack_0000ff82 = 0;
    in_stack_0000ff80 = 0x3cd;
    in_stack_0000ff7e = 0x157;
    uVar4 = 0x10;
  }
  FUN_1058_1d72(uVar4,in_stack_0000ff7e,in_stack_0000ff80,in_stack_0000ff82);
  return 0;
}


